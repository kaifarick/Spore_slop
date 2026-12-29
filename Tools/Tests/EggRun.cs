// Local macOS development fixture. Stage in Assets/_Project/Tests only for this build.
#if UNITY_STANDALONE_OSX && (DEVELOPMENT_BUILD || UNITY_EDITOR)
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SporeSlop.Genetics;
using SporeSlop.NetworkPlay;
using SporeSlop.NetworkPickup;
using SporeSlop.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public sealed class EggRun : MonoBehaviour
{
    static string Setting(string key) => Environment.GetEnvironmentVariable("LEAF_TEST_" + key);
    static double Clock => (DateTime.UtcNow.Ticks - DateTime.UnixEpoch.Ticks) * 1e-7;
    static readonly MethodInfo Interact = typeof(NetworkPlayerController).GetMethod("GrabRpc",
        BindingFlags.NonPublic | BindingFlags.Instance);

    NetworkManager _net;
    int _seat;
    NetworkGenes Me => _net.LocalClient.PlayerObject.GetComponent<NetworkGenes>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isEditor && !string.IsNullOrEmpty(Setting("DIR")))
            DontDestroyOnLoad(new GameObject("Local egg trial", typeof(EggRun)));
    }

    IEnumerator Start()
    {
        string dir = Setting("DIR");
        _seat = int.Parse(Setting("SEAT"));
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        yield return null;
        _net = NetworkManager.Singleton;
        var profiles = _net.GetComponent<PickupSession>().Profiles;
        bool pair = Setting("COUNT") == "2";
        bool hatch = Setting("HATCH") == "1";
        if (profiles.Persistent || (!pair && Setting("COUNT") != "4")) throw new InvalidOperationException("Fresh players required");
        profiles.SelectFounder(_seat % profiles.Forms.Length);
        var transport = (UnityTransport)_net.NetworkConfig.NetworkTransport;
        transport.SetConnectionData("127.0.0.1", ushort.Parse(Setting("PORT")), "127.0.0.1");
        if (!(_seat == 0 ? _net.StartHost() : _net.StartClient())) throw new InvalidOperationException("Start failed");
        yield return new WaitUntil(() => _net.LocalClient?.PlayerObject != null);
        File.WriteAllText(Path.Combine(dir, _seat + ".joined"), _net.LocalClientId + " " + profiles.NextFounder);
        var gate = Path.Combine(dir, "start");
        while (!File.Exists(gate)) yield return null;
        var start = long.Parse(File.ReadAllText(gate)) * .001;
        var team = FindObjectsByType<NetworkPlayerController>(FindObjectsSortMode.None)
            .Where(s => s.IsSpawned).OrderBy(s => s.OwnerClientId).ToArray();
        var nest = FindFirstObjectByType<NetworkNest>();
        void Place(int i, float x, float y, float z, int sign)
        {
            team[i].GetComponent<PlayerMovement>().ResetState(new Vector3(x,y,z), Quaternion.LookRotation(Vector3.right * sign));
        }
        void Grip(bool toss = false) => Interact.Invoke(team[_seat], new object[] { toss });
        void SetDown(Component egg, Vector3 position)
        {
            var body = egg.GetComponent<Rigidbody>();
            body.position = position;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }
        void Check(bool success, string reason)
        {
            if (!success) throw new InvalidOperationException(reason + " at " + (Clock - start) + " " + Me.Hint());
        }
        IEnumerator At(double t)
        {
            while (Clock - start < t) yield return null;
        }

        // Two builders try different sites from the same empty revision. The second keeps
        // their piece and takes it to the first builder's plot after the refusal.
        var build = nest.GetComponent<NestBuild>();
        var old = build.State.Revision;
        var home = new Vector3(2, 0, 1);
        var other = new Vector3(-2, 0, -1);
        var pieces = FindObjectsByType<NestSupply>(FindObjectsSortMode.None).OrderBy(p => p.NetworkObjectId).ToArray();
        var fork = pieces.First(p => p.Kind == NestStage.Fork);
        var grass = pieces.First(p => p.Kind == NestStage.Grass);
        yield return At(0);
        var view = _net.GetComponent<NetworkPlayerView>();
        view.HasFocus = () => true;
        Check(!build.Started && pieces.Length == 6, "Fresh island");
        if (_seat == 0)
        {
            Place(0,2,1.08f,-1.45f,1);
            Place(1,-2,1.08f,-2.8f,1);
            if (!pair)
            {
                Place(2,4,1.08f,2,-1);
                Place(3,3,1.08f,3,-1);
            }
            SetDown(fork,new Vector3(2.5f,.14f,-1.45f));
            SetDown(grass,new Vector3(-1.5f,.18f,-2.8f));
        }
        yield return At(.85);
        if (_seat < 2) Grip();
        yield return At(1.2);
        if (_seat == 0)
        {
            var flat = view.WorldDirection(Vector2.up);
            var at = home - new Vector3(flat.x,0,flat.y) * _net.GetComponent<NestSite>().Reach;
            Place(0,at.x,1.08f,at.z,1);
        }
        yield return At(1.7);
        if (_seat < 2)
        {
            Check(Me.Supply != 0, "Grip material");
            Me.UseHeld();
        }
        yield return At(2.3);
        if (_seat == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"preview.png"));
        yield return At(2.85);
        if (_seat == 0)
        {
            Check(Me.Placement.Active && Me.Hint().Contains("Заложить"), "Local preview");
            Me.UseHeld();
        }
        yield return At(2.93);
        if (_seat == 1) Me.BuildRpc(Me.Supply, old, other);
        yield return At(3.75);
        Check(build.State.Stage == NestStage.Fork && Vector3.Distance(build.State.Point, home)<.08f, "Race " + build.State.Point);
        if (_seat == 1) Check(Me.Supply != 0, "Rejected guest lost the grass");
        if (_seat == 0)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"first.png"));
            Place(1,2.4f,1.08f,1.95f,1);
        }
        yield return At(4.85);
        if (_seat == 1) Me.UseHeld();
        yield return At(5.85);
        Check(build.Ready && FindObjectsByType<NestSupply>(FindObjectsSortMode.None).Length == 4 &&
            Vector3.Distance(GameObject.Find("Nest").transform.position, home)<.08f, "Guest completion");
        Debug.Log("EGG shared nest " + build.State.Point);
        if (_seat == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"complete.png"));
        start += 6.6;
        yield return At(0);
        Guid previous = Me.CreatureId;
        var oldFruit = nest.GetComponent<NetworkForage>().Target.NetworkObjectId;
        void Born(int size)
        {
            Check(Me.CreatureId != previous && Me.Generation == 2 && Me.Choice.Number == 0 &&
                Me.EggCount == 0 && Me.StoredEggs == 0, "One new child");
            var family = profiles.Local.Active.Family;
            Check(family.Id == Me.CreatureId && family.First.Id == previous && family.Second != null, "Private lineage");
            Check(Me.BirthTraits != null && Me.CrackTime > 0, "Missing birth cue");
            if (pair) Check(Me.BirthTraits.Length == 0, "Founder offspring inherited unexpected traits");
            Check(nest.Flock.Ready == 0 && nest.Flock.EndsAt == 0 && nest.Conceived == 0 &&
                !build.Started && FindObjectsByType<NestSupply>(FindObjectsSortMode.None).Length == 6 &&
                !GameObject.Find("Nest egg 1") && FindObjectsByType<PhysicalEgg>(FindObjectsSortMode.None).Length == 0 &&
                FindObjectsByType<NetworkGenes>(FindObjectsSortMode.None).Length == size &&
                nest.GetComponent<NetworkForage>().Target.NetworkObjectId != oldFruit, "Fresh island");
            Debug.Log($"FLOCK seat {_seat} new generation {Me.Generation} size {size}");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"dawn-{_seat}.png"));
        }
        if (pair)
        {
            if (_seat == 0)
            {
                Place(0,1.25f,1.08f,1,1);
                Place(1,2.75f,1.08f,1,-1);
            }
            // Genuine reciprocal invitations. Ready owner helps with the second egg.
            for (int i = 0; i < 2; i++)
            {
                double t = 1 + i * 6;
                yield return At(t);
                if (_seat == i) Me.AnswerNest(false);
                yield return At(t+.8);
                if (_seat != i)
                {
                    Check(Me.Prompt.Action == NestAction.Answer, "Reciprocal invite");
                    Me.AnswerNest(false);
                }
                yield return At(t+1.6);
                if (_seat == 0)
                {
                    var item = FindObjectsByType<PhysicalEgg>(FindObjectsSortMode.None).Single();
                    var grip = team[1-i].GetComponent<PlayerGrab>();
                    typeof(PlayerGrab).GetMethod("Grab", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(grip,new object[]{item.GetComponent<SporeSlop.Interaction.Grabbable>()});
                }
                yield return At(t+2.35);
                if (_seat != i) Me.UseHeld();
                yield return At(t+3.15);
                if (_seat == i) Me.UseEgg(EggAction.Browse);
                yield return At(t+4);
                if (_seat == i) Me.UseEgg(EggAction.Confirm);
                yield return At(t+4.9);
                Check(Me.CreatureId == previous && nest.Conceived == i+1 &&
                    (nest.Flock.EndsAt > 0) == (i == 1) && nest.Flock.Chosen(1), "Partial agreement");
                if (_seat == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"ready-{i+1}.png"));
            }
            if (Setting("DROP") == "1")
            {
                if (_seat == 0)
                {
                    yield return At(14);
                    Check(Me.CreatureId == previous && nest.Flock.Total == 1 && nest.Flock.Ready == 0 &&
                        Me.StoredEggs == 1 && nest.Conceived == 1, "Survivor still owns their egg");
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir,"alone.png"));
                    Me.UseEgg(EggAction.Browse);
                    yield return At(14.55);
                    Me.UseEgg(EggAction.Confirm);
                    yield return At(20.4);
                    Check(nest.Flock.EndsAt == 0 && Me.CreatureId == previous && Me.StoredEggs == 1,
                        "A departing partner cannot authorize a hatch");
                    Debug.Log("FLOCK solo survived interrupt without rebirth");
                }
            }
            else
            {
                yield return At(17.6);
                Born(2);
                yield return At(_seat == 0 ? 19 : 18.3);
            }
            _net.Shutdown();
            yield return new WaitForSecondsRealtime(.42f);
            File.WriteAllText(Path.Combine(dir,_seat+".done"),"pair");
            Application.Quit();
            yield break;
        }
        if (Setting("CLUTCH") == "1")
        {
            // Arrange mixed clutches using host fixtures. The standard path below
            // separately exercises invitations, two real passes and the deposit input.
            int[] owners = { 2, 0, 3, 1, 0, 1, 3, 3, 0 };
            NetworkGenes Player(int i) => team[i].GetComponent<NetworkGenes>();
            var pan = FindFirstObjectByType<SporeSlop.PlayerCamera.PlayerCameraInput>().PanTilt;
            pan.PanAxis.Value = new[] { -39, 43, 149, -90 }[_seat];
            pan.TiltAxis.Value = new[] { 30, 34, 40, 27 }[_seat];
            void Towards(int i, Vector3 pos) => team[i].GetComponent<PlayerMovement>().ResetState(
                pos + Vector3.up * 1.08f, Quaternion.LookRotation(home - pos));
            if (_seat == 0)
            {
                if (hatch)
                {
                    // Fixed homozygous test parents avoid relying on a lucky roll.
                    // The host still uses real inheritance, ownership and egg selection.
                    void Trait(int seat, string name)
                    {
                        var actor = Player(seat);
                        var locus = actor.CreateRules().Loci.Single(l => l.name == name);
                        for (int copy = 0; copy < 2; copy++)
                            Check(actor.TryAbsorb(locus, Array.Empty<LocusDefinition>()), "Fixture " + name);
                    }
                    Trait(0, "LongArms");
                    Trait(1, "LongArms");
                    Trait(1, "FanGills");
                    Trait(2, "RoundBelly");
                    Trait(3, "RushFins");
                    typeof(NetworkNest).GetField("_random", BindingFlags.Instance | BindingFlags.NonPublic)
                        .SetValue(nest, new System.Random(13));
                }
                Towards(0, new Vector3(2,0,-1.2f));
                Towards(1, new Vector3(-.15f,0,1));
                Towards(2, new Vector3(2,0,2.4f));
                Towards(3, new Vector3(4.15f,0,1));
            }
            yield return At(1);
            var bowl = GameObject.Find("Nest").transform;
            for (int i = 0; i < 4; i++)
                Check(Player(i).Clutch == i+1 && bowl.Find($"Clutch {i+1}").GetComponent<Renderer>().enabled,
                    "Missing empty section " + i);
            if (_seat == 1) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"empty.png"));
            yield return At(1.35);
            if (_seat == 0)
            {
                var make = typeof(NetworkNest).GetMethod("Conceive", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (int i in owners) make.Invoke(nest, new object[] { Player(i), Player((i+1)%4) });
            }
            yield return At(2.5);
            var items = FindObjectsByType<PhysicalEgg>(FindObjectsSortMode.None).OrderBy(e => e.NetworkObjectId).ToArray();
            Check(items.Length == owners.Length && Me.StoredEggs == 0, "In transit");
            var looks = items.Select(e => e.transform.Find("GripVisual/Shell").GetComponent<MeshFilter>().sharedMesh).ToArray();
            Check(looks.Distinct().Count() == 4, "Expected four shell patterns");
            for (int i = 0; i < items.Length; i++) Check(items[i].Clutch == owners[i]+1, "Wrong loose mark");
            yield return At(3);
            if (_seat == 0)
            {
                var grip = team[2].GetComponent<PlayerGrab>();
                var take = typeof(PlayerGrab).GetMethod("Grab", BindingFlags.Instance | BindingFlags.NonPublic);
                foreach (var e in items.Reverse())
                {
                    take.Invoke(grip,new object[]{ e.GetComponent<SporeSlop.Interaction.Grabbable>() });
                    nest.Deposit(Player(2), e, e.Slot + 1);
                    Check(!e.IsSpawned, "Rejected deposit");
                }
                Towards(2, new Vector3(2,0,3.35f));
            }
            yield return At(4.5);
            Check(Me.StoredEggs == owners.Count(i => i == _seat), "Wrong personal count");
            var markers = new Color[4];
            var block = new MaterialPropertyBlock();
            string layout = "";
            for (int i = 0; i < owners.Length; i++)
            {
                var shell = bowl.Find($"Nest egg {i+1}");
                Check(shell.GetComponent<MeshFilter>().sharedMesh == looks[i], "Pattern changed after deposit");
                shell.GetComponent<Renderer>().GetPropertyBlock(block,0);
                markers[owners[i]] = block.GetColor("_BaseColor");
                var delta = Quaternion.Inverse(bowl.Find($"Clutch {owners[i]+1}").localRotation) * shell.localPosition;
                Check(delta.z > Mathf.Abs(delta.x), "Outside owner section " + i);
                layout += shell.localPosition.ToString("F3");
            }
            Check(markers.Distinct().Count() == 4, "Duplicate tints");
            for (int i = 0; i < team.Length; i++)
            {
                var name = i == _seat ? "Вы" : $"Игрок {i}";
                var label = view.Hud.transform.Find($"Clutches/Place {i+1}/Label").GetComponent<UnityEngine.UI.Text>();
                Check(label.text == $"{name}  ·  {owners.Count(p => p == i)}", "Mislabelled clutch");
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"nest-{_seat}.png"));
            Debug.Log($"CLUTCH {_seat} stored {Me.StoredEggs} RTT {(_seat == 0 ? 0 : transport.GetCurrentRtt(0))}");
            yield return At(5.1);
            if (_seat == 0) Place(1,.55f,1.08f,1,1);
            yield return At(6.1);
            if (_seat == 1) Me.UseEgg(EggAction.Browse);
            yield return At(7.05);
            Check((Me.Prompt.Action == NestAction.Choosing) == (_seat == 1), "Choice privacy");
            for (int i = 0; i < owners.Length; i++)
                Check((bowl.Find($"Nest egg {i+1}").localPosition.y > .3f) == (_seat == 1 && i == 3), "Selection");
            if (_seat == 1) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"choice.png"));
            yield return At(7.55);
            if (_seat == 1) Me.UseEgg(EggAction.Confirm);
            yield return At(8.7);
            Check(nest.Flock.Chosen(2) && nest.Flock.EndsAt == 0 && nest.Conceived == 9 &&
                Me.CreatureId == previous && Me.Choice.Number == (_seat == 1 ? 4 : 0), "No individual hatch");
            if (_seat == 1) Me.UseEgg(EggAction.Browse);
            if (_seat == 0)
            {
                Towards(0, new Vector3(2,0,-.32f));
                Towards(2, new Vector3(2,0,2.32f));
                Towards(3, new Vector3(3.32f,0,1));
            }
            yield return At(9.6);
            Check(nest.Flock.Ready == 0, "Editing revokes readiness");
            if (_seat == 1) Me.UseEgg(EggAction.Next);
            else if (_seat != 3) Me.UseEgg(EggAction.Browse);
            yield return At(10.5);
            if (_seat != 3) Me.UseEgg(EggAction.Confirm);
            yield return At(11.45);
            Check(nest.Flock.Ready == 14 && nest.Flock.EndsAt == 0 && Me.CreatureId == previous, "Three waiting");
            if (_seat == 1) Check(Me.Choice.Number == 6, "Second egg");
            if (_seat == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"three.png"));
            bool dropout = Setting("DROP") == "1";
            if (dropout && _seat == 3)
            {
                _net.Shutdown();
                yield return new WaitForSecondsRealtime(.42f);
                File.WriteAllText(Path.Combine(dir, _seat + ".done"), layout);
                Application.Quit();
                yield break;
            }
            yield return At(12.65);
            if (dropout)
            {
                Check(nest.Flock.Ready == 0 && nest.Flock.Total == 3 && Me.Choice.Number == 0 &&
                    !bowl.Find("Clutch 4").GetComponent<Renderer>().enabled &&
                    bowl.Find("Nest egg 3").localPosition.magnitude < .5f && nest.Conceived == 6, "Roster reset");
                Me.UseEgg(EggAction.Browse);
            }
            else if (_seat == 3) Me.UseEgg(EggAction.Browse);
            yield return At(13.45);
            if (dropout || _seat == 3) Me.UseEgg(EggAction.Confirm);
            yield return At(14.35);
            Check(nest.Flock.EndsAt > 0 && Me.CreatureId == previous, "Countdown");
            if (_seat == 1) Check(Me.Choice.Number == 6, "Roster change forgot the chosen egg");
            if (_seat == 0) Me.UseEgg(EggAction.Withdraw);
            yield return At(15.15);
            Check(nest.Flock.EndsAt == 0 && !nest.Flock.Chosen(1) && nest.Flock.Chosen(2), "Withdraw");
            Check(Me.BirthTraits == null && !GameObject.Find("Hatch 1"), "Premature disclosure");
            if (_seat == 0) Me.UseEgg(EggAction.Browse);
            yield return At(16);
            if (_seat == 0) Me.UseEgg(EggAction.Confirm);
            yield return At(17);
            if (_seat == 0) Towards(0, new Vector3(2,0,-1.7f));
            yield return At(17.95);
            Check(nest.Flock.EndsAt == 0 && nest.Flock.Chosen(1) && !nest.Flock.Present(1), "Left rim");
            if (_seat == 0) Towards(0, new Vector3(2,0,-.32f));
            yield return At(19.25);
            Check(nest.Flock.EndsAt > _net.ServerTime.Time + 2.5 && Me.CreatureId == previous, "Restart timer");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"all-{_seat}.png"));
            if (_seat == 0)
            {
                var stock = (System.Collections.IDictionary)typeof(NetworkNest).GetField("_eggs",
                    BindingFlags.NonPublic | BindingFlags.Instance).GetValue(nest);
                for (int i = 0; i < (dropout ? 3 : 4); ++i)
                {
                    var eggs = (System.Collections.Generic.List<(int slot,SporeSlop.Genetics.CreatureRecord child)>)stock[Player(i).OwnerClientId];
                    var expected = eggs.Single(e => e.slot + 1 == Player(i).Choice.Number).child;
                    File.WriteAllText(Path.Combine(dir,i+".expected"),expected.Family.Id.ToString());
                }
            }
            yield return At(22);
            Check(Me.CreatureId == previous, "Early hatch");
            yield return At(24.6);
            Born(dropout ? 3 : 4);
            Check(Me.CreatureId.ToString() == File.ReadAllText(Path.Combine(dir,_seat+".expected")), "Wrong egg");
            if (hatch)
            {
                var children = FindObjectsByType<NetworkGenes>(FindObjectsSortMode.None).OrderBy(a => a.Clutch).ToArray();
                var expected = new[] { "Длинные лапы ×2", "Жабры-веера", "Тяжёлое брюхо", "Беговые плавники" };
                foreach (var child in children)
                {
                    Check(child.BirthTraits.Contains(expected[child.Clutch - 1]), "Missing visible trait " + child.Clutch);
                    Check(child.BirthTraits.Length == (child.Clutch == 2 ? 3 : 2), "Unexpected number of traits");
                }
                yield return At(26.4);
                Check(!GameObject.Find("Hatch 1") && !GameObject.Find("Hatch 4"), "Lingering shell");
                var recap = GameObject.Find("Flock").GetComponentsInChildren<UnityEngine.UI.Text>();
                Check(recap.Count(row => row.text.Contains("</b>")) == children.Length, "Incomplete summary");
                Debug.Log("DAWN " + string.Join(" / ", children.Select(c => c.FormName + " " + string.Join(", ", c.BirthTraits))));
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"recap-{_seat}.png"));
                yield return At(31.8);
                Check(!GameObject.Find("Flock"), "Summary did not clear");
                yield return At(_seat == 0 ? 33.3 : 32.4);
            }
            yield return At(_seat == 0 ? 26.5 : 25.6);
            _net.Shutdown();
            yield return new WaitForSecondsRealtime(.42f);
            File.WriteAllText(Path.Combine(dir, _seat + ".done"), layout);
            Application.Quit();
            yield break;
        }
        if (_seat == 0)
        {
            Place(0,14.2f,3.08f,0,1);
            Place(1,15.55f,3.08f,0,-1);
            Place(2,home.x,1.08f,home.z,1);
            Place(3,19.05f,3.08f,2,-1);
        }
        yield return At(1);
        if (_seat == 1) Me.AnswerNest(false);
        yield return At(1.7);
        if (_seat == 0)
        {
            Check(Me.Prompt.Action == NestAction.Answer, "No invitation away from nest");
            Me.AnswerNest(false);
        }
        yield return At(2.6);
        var egg = FindObjectsByType<PhysicalEgg>(FindObjectsSortMode.None).Single();
        var id = egg.NetworkObjectId;
        Check(egg.transform.Find("GripVisual/Shell") && nest.Conceived == 1 && !GameObject.Find("Nest egg 1"), "Wrong world state");
        var pattern = egg.transform.Find("GripVisual/Shell").GetComponent<MeshFilter>().sharedMesh;
        Check(egg.Clutch == 2, "Inviter mark");
        Check(Me.EggCount == (_seat == 1 ? 1 : 0) && Me.StoredEggs == 0, "Owner");
        Check(Vector3.Distance(egg.transform.position, team[1].transform.position) < 2, "Spawned far from pair");
        void Holder(ulong who)
        {
            var all = FindObjectsByType<PhysicalEgg>(FindObjectsSortMode.None);
            Check(all.Length == 1 && egg && egg.IsSpawned && egg.NetworkObjectId == id, "Egg identity");
            var actual = egg.GetComponent<NetworkGrabbable>().HolderClientId;
            Check(actual == who && egg.GetComponent<Collider>().enabled == (who == ulong.MaxValue),
                $"Expected {who}, saw {actual}, egg at {egg.transform.position}");
        }
        Holder(ulong.MaxValue);
        yield return At(3);
        if (_seat == 0)
        {
            Place(1,19.05f,3.08f,0,-1);
            var pickup = egg.transform.position;
            Place(0,pickup.x-.56f,3.08f,pickup.z,1);
        }
        yield return At(3.55);
        if (_seat == 0) Grip();
        yield return At(3.9);
        if (_seat == 0) Place(0,15.55f,3.08f,0,1);
        yield return At(4.35);
        Holder(0);
        if (_seat == 0)
        {
            Check(Me.Hint().Contains("Яйцо друга") && Me.Hint().Contains("Игрок 1"), "Wrong carrier hint");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"carry.png"));
        }
        yield return At(4.9);
        if (_seat == 1) Grip();
        yield return At(5);
        if (_seat == 0) Grip(true);
        yield return At(5.95);
        Holder(1);
        if (_seat == 1)
        {
            Check(Me.Hint().Contains("Ваше яйцо"), "Wrong owner hint");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,"catch.png"));
        }
        yield return At(6.2);
        if (_seat == 0)
        {
            Place(0,15.55f,3.08f,-3,1);
            Place(3,15.55f,3.08f,0,1);
        }
        yield return At(7.1);
        if (_seat == 3) Grip();
        yield return At(7.2);
        if (_seat == 1) Grip(true);
        yield return At(8.15);
        Holder(3);
        var rtt = _seat == 0 ? 0 : transport.GetCurrentRtt(NetworkManager.ServerClientId);
        Debug.Log($"EGG passes id={id} RTT={rtt}");
        if (_seat != 3)
        {
            yield return At(9.7);
            Holder(ulong.MaxValue);
            if (_seat == 0)
            {
                Place(1,home.x-.7f,1.08f,home.z,1);
                Place(2,home.x+.7f,1.08f,home.z,-1);
                SetDown(egg,home + new Vector3(.12f,.34f,0));
            }
            yield return At(10.65);
            if (_seat == 1) Me.UseEgg(EggAction.Browse);
            if (_seat == 2) Grip();
            yield return At(11.45);
            Holder(2);
            Check(Me.Prompt.Action != NestAction.Choosing && Me.StoredEggs == 0, "Premature choice");
            if (_seat == 2) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"deposit.png"));
            yield return At(11.75);
            if (_seat == 2) Me.UseHeld();
            yield return At(12.45);
            Check(!egg && GameObject.Find("Nest egg 1") && nest.Conceived == 1, "Delivery");
            Check(GameObject.Find("Nest egg 1").GetComponent<MeshFilter>().sharedMesh == pattern, "Pass changed pattern");
            Check(Me.StoredEggs == (_seat == 1 ? 1 : 0), "Recipient");
            if (_seat == 1) ScreenCapture.CaptureScreenshot(Path.Combine(dir,"nest.png"));
            if (_seat != 0) Me.UseEgg(EggAction.Browse);
            yield return At(13.45);
            Check((Me.Prompt.Action == NestAction.Choosing) == (_seat == 1), "Choice");
            if (_seat == 1) Me.UseEgg(EggAction.Confirm);
            yield return At(14.8);
            Check(nest.Conceived == 1 && GameObject.Find("Nest egg 1") && Me.Generation == 1 &&
                nest.Flock.Chosen(2) && nest.Flock.EndsAt == 0, "Awaiting two other owners");
            Debug.Log("EGG friend deposit and owner ready");
            if (_seat == 0) yield return At(15.7);
        }
        _net.Shutdown();
        yield return new WaitForSecondsRealtime(.42f);
        File.WriteAllText(Path.Combine(dir, _seat + ".done"), id.ToString());
        Application.Quit();
    }
}
#endif
