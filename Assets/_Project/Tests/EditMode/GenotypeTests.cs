using System;
using System.Collections.Generic;
using NUnit.Framework;
using SporeSlop.Genetics;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace SporeSlop.Tests.EditMode
{
    public class GenotypeTests
    {
        readonly List<LocusDefinition> _definitions = new();

        [TearDown]
        public void DestroyDefinitions()
        {
            foreach (var definition in _definitions)
                UnityEngine.Object.DestroyImmediate(definition);

            _definitions.Clear();
        }

        [Test]
        public void ReadsCopiesFromThreeAuthoredLoci()
        {
            var first = Define("first", "A", "a");
            var second = Define("second", "B", "b");
            var third = Define("third", "C", "c");
            var genotype = new Genotype(new (LocusDefinition, IReadOnlyList<string>)[]
            {
                (third, new[] { "c", "c" }),
                (first, new[] { "A", "a" }),
                (second, new[] { "B", "B" })
            });

            first.name = "Renamed";
            Assert.That(genotype.TryGetAlleles("first", out var alleles), Is.True);
            Assert.That(alleles, Is.EqualTo(new[] { "A", "a" }));
            Assert.That(genotype.TryGetAlleles("second", out alleles), Is.True);
            Assert.That(alleles, Is.EqualTo(new[] { "B", "B" }));
            Assert.That(genotype.TryGetAlleles("third", out alleles), Is.True);
            Assert.That(alleles, Is.EqualTo(new[] { "c", "c" }));
            Assert.That(genotype.TryGetAlleles("missing", out _), Is.False);
        }

        [Test]
        public void EachCreatureKeepsItsOwnAlleleCopies()
        {
            var locus = Define("first", "A", "a");
            var copies = new[] { "A", "a" };
            var first = Make(locus, copies);
            copies[0] = "a";
            var second = Make(locus, copies);

            Assert.That(first.TryGetAlleles("first", out var firstAlleles), Is.True);
            Assert.That(second.TryGetAlleles("first", out var secondAlleles), Is.True);
            Assert.That(firstAlleles, Is.EqualTo(new[] { "A", "a" }));
            Assert.That(secondAlleles, Is.EqualTo(new[] { "a", "a" }));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)firstAlleles)[0] = "a");
        }

        [Test]
        public void EditingOneCopyKeepsTheOriginalAndAllOtherLoci()
        {
            var original = new Genotype(new (LocusDefinition, IReadOnlyList<string>)[]
            {
                (Define("first", "A", "a"), new[] { "a", "a" }),
                (Define("second", "B", "b"), new[] { "b", "B" })
            });
            var changed = original.WithAllele("first", 1, "A");
            original.TryGetAlleles("first", out var before);
            changed.TryGetAlleles("first", out var after);
            changed.TryGetAlleles("second", out var other);
            Assert.That(before, Is.EqualTo(new[] { "a", "a" }));
            Assert.That(after, Is.EqualTo(new[] { "a", "A" }));
            Assert.That(other, Is.EqualTo(new[] { "b", "B" }));
            Assert.Throws<ArgumentException>(() => changed.WithAllele("first", 1, "B"));
            Assert.Throws<ArgumentException>(() => changed.WithAllele("missing", 0, "A"));
            Assert.Throws<ArgumentOutOfRangeException>(() => changed.WithAllele("first", 2, "A"));
            Assert.Throws<ArgumentOutOfRangeException>(() => changed.WithAllele("first", -1, "A"));
        }

        [Test]
        public void AllParentPairsTransmitOneCopyEachAndCarriersCanHaveARecessiveChild()
        {
            var locus = Define("arms", "A", "a");
            var genome = new DiploidGenome(new[] { locus });
            var random = new Random(254);
            foreach (uint father in new uint[] { 0, 1, 2, 3 })
            foreach (uint mother in new uint[] { 0, 1, 2, 3 })
            {
                var counts = new int[4];
                var first = genome.FromCopies(father);
                var second = genome.FromCopies(mother);
                const int trials = 2048;
                for (int i = 0; i < trials; ++i)
                    counts[genome.PackCopies(genome.Inherit(first, second, random))]++;
                float a = father == 0 ? 0f : father == 3 ? 1f : 0.5f;
                float b = mother == 0 ? 0f : mother == 3 ? 1f : 0.5f;
                var expected = new[] { (1-a)*(1-b), a*(1-b), (1-a)*b, a*b };
                for (int i = 0; i < 4; i++)
                    Assert.That(counts[i], Is.EqualTo(expected[i] * trials).Within(
                        expected[i] == 0 || expected[i] == 1 ? 0 : trials * 0.05f));
            }
        }

        [Test]
        public void OffspringKeepBothAncestorsAndTheirOwnTraitsAcrossGenerations()
        {
            LocusDefinition Read(string name) =>
                AssetDatabase.LoadAssetAtPath<LocusDefinition>($"Assets/_Project/Genetics/{name}.asset");
            var arms = Read("PowerArms");
            var belly = Read("RoundBelly");
            var rules = new DiploidGenome(new[] { arms, belly, Read("FanGills"), Read("ReefPlates"), Read("RushFins") });
            var first = CreatureRecord.Founder(rules);
            var second = CreatureRecord.Founder(rules);
            var rng = new Random(87);
            // AA at one locus per parent guarantees both the benefit and the downside.
            CreatureRecord Both(CreatureRecord parent, LocusDefinition locus) =>
                parent.WithMutation(parent.Genes.WithAllele(locus.Id, 0, locus.Dominant)
                    .WithAllele(locus.Id, 1, locus.Dominant));
            var changed = Both(first, arms);
            Assert.That(changed.Family.Id, Is.EqualTo(first.Family.Id));
            Assert.Throws<ArgumentException>(() => changed.Offspring(first, rules, rng));
            var child = changed.Offspring(Both(second, belly), rules, rng);
            var before = rules.PackCopies(child.Genes);
            second = Both(second, arms);
            Assert.That(rules.PackCopies(child.Genes), Is.EqualTo(before));
            Assert.That(child.Genes.TryGetAlleles(arms.Id, out var inherited), Is.True);
            Assert.That(inherited, Is.EqualTo(new[] { arms.Dominant, arms.Recessive }));
            var traits = rules.Express(child.Genes);
            Assert.That(traits.ThrowFactor, Is.GreaterThan(1f));
            Assert.That(traits.JumpFactor, Is.LessThan(1f));
            Assert.That(child.Family.Generation, Is.EqualTo(2));
            Assert.That(child.Family.First.Id, Is.EqualTo(first.Family.Id));
            Assert.That(child.Family.Second.Id, Is.EqualTo(second.Family.Id));
            var grandchild = CreatureRecord.Founder(rules).Offspring(child, rules, rng);
            Assert.That(grandchild.Family.Generation, Is.EqualTo(3));
            Assert.That(grandchild.Family.Second.First.Id, Is.EqualTo(first.Family.Id));
            Assert.That(grandchild.Family.Id, Is.Not.EqualTo(child.Family.Id));
        }

        [Test]
        public void PrivateCopyOrderAndSeedAreStableAcrossAuthoringOrder()
        {
            var arms = Define("arms", "A", "a");
            var gills = Define("gills", "G", "g");
            var a = new DiploidGenome(new[] { arms, gills });
            var b = new DiploidGenome(new[] { gills, arms });
            var parent = a.FromCopies(9);
            Assert.That(b.PackCopies(parent), Is.EqualTo(9u));
            Assert.That(a.PackCopies(a.Inherit(parent, parent, new Random(7))),
                Is.EqualTo(b.PackCopies(b.Inherit(parent, parent, new Random(7)))));
            Assert.Throws<ArgumentException>(() => new DiploidGenome(new[] { arms, arms }));
            Assert.Throws<InvalidOperationException>(() => new DiploidGenome(new[] { Define("mono", "A") }));
        }

        [Test]
        public void SnapshotPreservesBothCopiesAndSharedAncestorsWithoutSavingTheirGenotypes()
        {
            var rules = new DiploidGenome(SporePool());
            var a = CreatureRecord.Founder(rules).WithMutation(rules.FromCopies(7));
            var b = CreatureRecord.Founder(rules);
            var rng = new Random(514);
            var one = a.Offspring(b, rules, rng);
            var two = b.Offspring(a, rules, rng);
            var child = one.Offspring(two, rules, rng).WithMutation(rules.FromCopies(542));
            var json = JsonUtility.ToJson(CreatureSnapshot.Capture(child, rules));
            Assert.That(json.Split("\"genes\"").Length, Is.EqualTo(2));
            var restored = JsonUtility.FromJson<CreatureSnapshot>(json).Restore(rules);
            Assert.That(restored.Family.Id, Is.EqualTo(child.Family.Id));
            Assert.That(restored.Family.Generation, Is.EqualTo(3));
            Assert.That(restored.Family.First.First, Is.SameAs(restored.Family.Second.Second));
            Assert.That(restored.Family.First.Second.Id, Is.EqualTo(b.Family.Id));
            Assert.That(rules.PackCopies(restored.Genes), Is.EqualTo(542u));
        }

        [Test]
        public void SnapshotRejectsMissingParentsInvalidAllelesAndFutureVersions()
        {
            var rules = new DiploidGenome(new[] { Define("arms", "strong", "ordinary") });
            var first = CreatureRecord.Founder(rules);
            var child = first.Offspring(CreatureRecord.Founder(rules), rules, new Random(1));
            var json = JsonUtility.ToJson(CreatureSnapshot.Capture(child, rules));
            void Read(string data) => JsonUtility.FromJson<CreatureSnapshot>(data).Restore(rules);
            Assert.Throws<System.IO.InvalidDataException>(() => Read(json.Replace("\"version\":4", "\"version\":6")));
            Assert.Throws<System.IO.InvalidDataException>(() => Read(json.Replace(first.Family.Id.ToString("N"), child.Family.Id.ToString("N"))));
            Assert.Throws<ArgumentException>(() => Read(json.Replace("ordinary", "invalid")));
        }

        [Test]
        public void ProfileFileReplacesAtomicallyAndRecoversLatestBodyAfterDamage()
        {
            var directory = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            var rules = new DiploidGenome(SporePool());
            var first = CreatureRecord.Founder(rules);
            var second = CreatureRecord.Founder(rules);
            CreatureRecord Read(string json) => JsonUtility.FromJson<CreatureSnapshot>(json).Restore(rules);
            try
            {
                using (var file = new CreatureProfileFile(directory))
                {
                    Assert.That(file.Load<CreatureRecord>(Read), Is.Null);
                    Assert.Throws<System.IO.IOException>(() => new CreatureProfileFile(directory));
                    file.Save(JsonUtility.ToJson(CreatureSnapshot.Capture(first, rules)));
                    file.Save(JsonUtility.ToJson(CreatureSnapshot.Capture(second, rules)));
                }
                using var reopened = new CreatureProfileFile(directory);
                Assert.That(reopened.Load<CreatureRecord>(Read).Family.Id, Is.EqualTo(second.Family.Id));
                System.IO.File.WriteAllText(System.IO.Path.Combine(directory, "lineage.json"), "{");
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, "Повреждён профиль Плюха. Проверяю резервную копию.");
                Assert.That(reopened.Load<CreatureRecord>(Read).Family.Id, Is.EqualTo(second.Family.Id));
                Assert.That(reopened.Recovered, Is.True);
            }
            finally
            {
                if (System.IO.Directory.Exists(directory)) System.IO.Directory.Delete(directory, true);
            }
        }

        [Test]
        public void HistoryKeepsMoreThan32GenerationsAndNoArchivedGenotypes()
        {
            var rules = new DiploidGenome(SporePool());
            var profile = new CreatureProfile();
            var root = CreatureRecord.Founder(rules);
            profile.Confirm(root);
            var rng = new Random(23);
            var parent = CreatureRecord.Founder(rules);
            for (int i = 0; i < 50; i++)
                profile.Confirm(profile.Active.Offspring(parent, rules, rng));
            var json = profile.Encode(rules);
            profile = CreatureProfile.Decode(json, rules);
            Assert.That(profile.Active.Family.Generation, Is.EqualTo(51));
            Assert.That(profile.History.Count, Is.Zero);
            var first = profile.Active.Family;
            while (first.First != null) first = first.First;
            Assert.That(first.Id, Is.EqualTo(root.Family.Id));
            var last = profile.Active.Family.Id;
            profile.Confirm(CreatureRecord.Founder(rules));
            json = profile.Encode(rules);
            profile = CreatureProfile.Decode(json, rules);
            Assert.That(profile.Active.Family.Generation, Is.EqualTo(1));
            Assert.That(profile.Active.Family.First, Is.Null);
            Assert.That(profile.History.Count, Is.EqualTo(1));
            Assert.That(profile.History[0].Id, Is.EqualTo(last));
            Assert.That(profile.History[0].Generation, Is.EqualTo(51));
            Assert.That(json.Split("\"genes\"").Length, Is.EqualTo(2));
        }

        [Test]
        public void LongevityTakesOneCopyFromEachParentButNoLivedOrAddedTime()
        {
            var rules = new DiploidGenome(SporePool());
            var early = CreatureRecord.Founder(rules, new Longevity(-1, -1));
            var late = CreatureRecord.Founder(rules, new Longevity(1, 1));
            Assert.That(early.LifespanSeconds, Is.EqualTo(96 * 60));
            Assert.That(late.LifespanSeconds, Is.EqualTo(144 * 60));
            early.ConfirmAge(3200);
            Assert.That(early.TryExtend(), Is.True);
            var child = early.Offspring(late, rules, new Random(87));
            Assert.That(child.Longevity.First, Is.EqualTo(-1));
            Assert.That(child.Longevity.Second, Is.EqualTo(1));
            Assert.That(child.LifespanSeconds, Is.EqualTo(120 * 60));
            Assert.That(child.AgeSeconds, Is.Zero);
            Assert.That(child.ExtensionSeconds, Is.Zero);
            var rng = new Random(64);
            var outcomes = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 128; i++)
                outcomes.Add(child.Longevity.Inherit(child.Longevity, rng).NaturalSeconds);
            Assert.That(outcomes, Is.EquivalentTo(new[] { 96 * 60, 120 * 60, 144 * 60 }));
        }

        [Test]
        public void IdlePauseCountsOnlyTheActivePartOfTheCrossingFrame()
        {
            var clock = new LifeClock();
            var body = CreatureRecord.Founder(new DiploidGenome(SporePool()));
            clock.Tick(body, 3, 5, false);
            clock.Tick(body, 4, 5, false);
            clock.Tick(body, 200, 5, false);
            Assert.That(body.AgeSeconds, Is.EqualTo(5));
            Assert.That(clock.Paused, Is.True);
            clock.Tick(body, 10, 5, true);
            Assert.That(clock.Paused, Is.False);
            clock.Tick(body, 4, 5, false);
            clock.Activity();
            clock.Tick(body, 3, 5, false);
            Assert.That(body.AgeSeconds, Is.EqualTo(22));
        }

        [Test]
        public void ExtensionSurvivesMutationRestartAndOldLimitButCannotBuyImmortality()
        {
            var clock = new LifeClock();
            var rules = new DiploidGenome(SporePool());
            var body = CreatureRecord.Founder(rules, new Longevity(0, 1));
            var limit = body.LifespanSeconds;
            body.ConfirmAge(limit - .1);
            Assert.That(body.TryExtend(), Is.True);
            var profile = new CreatureProfile();
            profile.Confirm(body.WithMutation(rules.FromCopies(1)));
            var json = profile.Encode(rules);
            var restored = CreatureProfile.Decode(json, rules).Active;
            clock.Tick(restored, 1, 90, true);
            Assert.That(restored.AgeSeconds, Is.GreaterThan(limit));
            Assert.That(restored.LifespanSeconds, Is.EqualTo(limit + 1800));
            Assert.That(restored.TryExtend(), Is.False);
            clock.Tick(restored, 20000, 90, true);
            Assert.That(restored.AgeSeconds, Is.EqualTo(restored.LifespanSeconds));
            var unextended = CreatureRecord.Founder(rules);
            unextended.ConfirmAge(unextended.LifespanSeconds);
            Assert.That(unextended.TryExtend(), Is.False);
            Assert.Throws<System.IO.InvalidDataException>(() =>
                CreatureProfile.Decode(json.Replace("\"extensionSeconds\":1800", "\"extensionSeconds\":1801"), rules));
            Assert.Throws<ArgumentException>(() =>
                CreatureProfile.Decode(json.Replace("\"longevitySecond\":1", "\"longevitySecond\":2"), rules));
        }

        [Test]
        public void LegacyProfileKeepsItsIndividualAndGetsNeutralLongevityOnce()
        {
            var rules = new DiploidGenome(SporePool());
            var body = CreatureRecord.Founder(rules);
            body.ConfirmAge(41.5);
            var profile = new CreatureProfile();
            profile.Confirm(body);
            string legacy = profile.Encode(rules).Replace("\"version\":5", "\"version\":1").Replace("\"version\":4", "\"version\":1")
                .Replace(",\"longevityFirst\":0,\"longevitySecond\":0", "");
            var loaded = CreatureProfile.Decode(legacy, rules);
            Assert.That(loaded.Active.Family.Id, Is.EqualTo(body.Family.Id));
            Assert.That(loaded.Active.AgeSeconds, Is.EqualTo(41.5));
            Assert.That(loaded.Active.LifespanSeconds, Is.EqualTo(Longevity.BaseSeconds));
            Assert.That(loaded.Encode(rules), Does.Contain("\"version\":5"));
        }

        [Test]
        public void AgingUsesMonotonicAbsoluteCheckpoints()
        {
            var body = CreatureRecord.Founder(new DiploidGenome(SporePool()));
            body.ConfirmAge(23.125);
            body.ConfirmAge(23.125);
            body.ConfirmAge(16);
            Assert.Throws<ArgumentOutOfRangeException>(() => body.ConfirmAge(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => body.ConfirmAge(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => body.ConfirmAge(-1));
            Assert.That(body.AgeSeconds, Is.EqualTo(23.125));
        }

        [Test]
        public void CurrentBodyKeepsElapsedLifeAcrossSaveAndMutationButChildrenStartAtZero()
        {
            var rules = new DiploidGenome(SporePool());
            var serialized = JsonUtility.ToJson(CreatureSnapshot.Capture(CreatureRecord.Founder(rules), rules));
            serialized = serialized.Replace("\"ageSeconds\":0.0", "\"ageSeconds\":85.5")
                .Replace("\"extensionSeconds\":0.0", "\"extensionSeconds\":31.0");
            var aged = JsonUtility.FromJson<CreatureSnapshot>(serialized).Restore(rules).WithMutation(rules.FromCopies(4));
            var profile = new CreatureProfile();
            profile.Confirm(aged);
            var restored = CreatureProfile.Decode(profile.Encode(rules), rules).Active;
            Assert.That(restored.AgeSeconds, Is.EqualTo(85.5));
            Assert.That(restored.ExtensionSeconds, Is.EqualTo(31));
            var child = restored.Offspring(CreatureRecord.Founder(rules), rules, new Random(3));
            Assert.That(child.AgeSeconds, Is.Zero);
            Assert.That(child.ExtensionSeconds, Is.Zero);
        }

        [Test]
        public void NewerProfileIsNeverSilentlyReplacedByAnOlderBackup()
        {
            var rules = new DiploidGenome(SporePool());
            var profile = new CreatureProfile();
            profile.Confirm(CreatureRecord.Founder(rules));
            string directory = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            try
            {
                using var file = new CreatureProfileFile(directory);
                file.Save(profile.Encode(rules));
                string main = System.IO.Path.Combine(directory, "lineage.json");
                const string future = "{\"version\":6}";
                System.IO.File.WriteAllText(main, future);
                Assert.Throws<NotSupportedException>(() => file.Load(data => CreatureProfile.Decode(data, rules)));
                Assert.That(System.IO.File.ReadAllText(main), Is.EqualTo(future));
            }
            finally
            {
                if (System.IO.Directory.Exists(directory)) System.IO.Directory.Delete(directory, true);
            }
        }

        [TestCase("grebnik", "plyukh-ochre")]
        [TestCase("soft-plyukh", "longsnout")]
        [TestCase("longsnout", "stout")]
        [TestCase("stout", "soft-plyukh")]
        public void ModularFormsFreezeAtConceptionAndKeepTheModelThroughSaves(string first, string second)
        {
            var rules = new DiploidGenome(SporePool(), "plyukh-ochre", "grebnik", "soft-plyukh", "longsnout", "stout");
            var a = CreatureRecord.Founder(rules, model: first);
            var b = CreatureRecord.Founder(rules, model: second);
            var rng = new Random(814);
            int fromA = 0;
            for (int i = 0; i < 1000; i++)
            {
                var child = a.Offspring(b, rules, rng);
                Assert.That(child.ModelId, Is.EqualTo(a.ModelId).Or.EqualTo(b.ModelId));
                if (child.ModelId == a.ModelId) fromA++;
                var mutated = child.WithMutation(rules.FromCopies(7));
                Assert.That(mutated.ModelId, Is.EqualTo(child.ModelId));
                var restored = CreatureSnapshot.Capture(mutated, rules).Restore(rules);
                Assert.That(restored.ModelId, Is.EqualTo(child.ModelId));
                Assert.That(restored.Family.Id, Is.EqualTo(child.Family.Id));
            }
            Assert.That(fromA, Is.InRange(440, 560));
            Assert.That(a.Offspring(CreatureRecord.Founder(rules, model: a.ModelId), rules, rng).ModelId,
                Is.EqualTo(a.ModelId));
            Assert.Throws<ArgumentException>(() => CreatureRecord.Founder(rules, model: "missing"));
            Assert.Throws<ArgumentException>(() => new DiploidGenome(SporePool(), "plyukh-ochre", "plyukh-ochre"));
        }

        [Test]
        public void ModularProfileRetainsLegacyOchreAndRefusesUnsupportedModels()
        {
            var rules = new DiploidGenome(SporePool(), "plyukh-ochre", "grebnik");
            var body = CreatureRecord.Founder(rules);
            var profile = new CreatureProfile();
            profile.Confirm(body);
            string legacy = profile.Encode(rules).Replace("\"version\":5", "\"version\":2").Replace("\"version\":4", "\"version\":2");
            var restored = CreatureProfile.Decode(legacy, rules);
            Assert.That(restored.Active.Family.Id, Is.EqualTo(body.Family.Id));
            Assert.That(restored.Active.ModelId, Is.EqualTo("plyukh-ochre"));
            Assert.Throws<NotSupportedException>(() => CreatureProfile.Decode(legacy.Replace("plyukh-ochre", "absent"), rules));
            var swapped = CreatureProfile.Decode(legacy.Replace("plyukh-ochre", "grebnik"), rules);
            Assert.Throws<System.IO.InvalidDataException>(() => restored.Confirm(swapped.Active));
            Assert.That(CreatureProfile.Decode(swapped.Encode(rules), rules).Active.ModelId, Is.EqualTo("grebnik"));
        }

        [Test]
        public void ModularAppearanceHasOnePublicBitPerExpressedLocusRegardlessOfCopyCountOrOrder()
        {
            var pool = SporePool();
            var a = new DiploidGenome(pool);
            Array.Reverse(pool);
            var b = new DiploidGenome(pool);
            Assert.That(a.Visible(a.Founder()), Is.Zero);
            foreach (var trait in pool)
            {
                Assert.That(a.TryMutate(a.Founder(), trait, out var first), Is.True);
                Assert.That(a.TryMutate(first, trait, out var second), Is.True);
                Assert.That(a.Visible(first), Is.EqualTo(b.VisibleBit(trait)));
                Assert.That(a.Visible(first), Is.EqualTo(b.Visible(second)));
                Assert.That(a.PackCopies(first), Is.Not.EqualTo(a.PackCopies(second)));
            }
        }

        static LocusDefinition ActiveGene(string name) =>
            AssetDatabase.LoadAssetAtPath<LocusDefinition>($"Assets/_Project/Genetics/{name}.asset");

        sealed class Transmission : Random
        {
            int _bits;
            public Transmission(int bits) => _bits = bits;
            public override int Next(int maxValue)
            {
                Assert.That(maxValue, Is.EqualTo(2));
                int copy = _bits & 1;
                _bits >>= 1;
                return copy;
            }
        }

        [Test]
        public void IndependentActionsExpressOnceAndTwoCopiesTransmitEveryTime()
        {
            var sneeze = ActiveGene("Sneeze");
            var spring = ActiveGene("SpringTail");
            var rules = new DiploidGenome(new[] { spring, sneeze });
            var founder = rules.Founder();
            Assert.That(rules.TryMutate(founder, sneeze, out var a), Is.True);
            Assert.That(rules.TryMutate(founder, spring, out var b), Is.True);
            Assert.That(rules.CanMutate(a, sneeze), Is.False);
            Assert.That(rules.TryMutate(a, sneeze, out _), Is.False);
            Assert.That(rules.CanDraw(a, new[] { sneeze }), Is.False);
            var results = new int[4];
            var both = MutationAction.Sneeze | MutationAction.SpringTail;
            for (int pick = 0; pick < 16; ++pick)
            {
                var child = rules.Inherit(a, b, new Transmission(pick));
                var phenotype = rules.Express(rules.FromCopies(rules.PackCopies(child)));
                ++results[(int)phenotype.Actions];
                Assert.That(phenotype.JumpFactor, Is.EqualTo(1));
                Assert.That(phenotype.ThrowFactor, Is.EqualTo(1));
                Assert.That(rules.ExpressVisible(rules.Visible(child)).Actions, Is.EqualTo(phenotype.Actions));
                var guaranteed = rules.Inherit(rules.FromCopies(15), founder, new Transmission(pick));
                Assert.That(rules.Express(guaranteed).Actions, Is.EqualTo(both));
                Assert.That(rules.PackCopies(guaranteed), Is.EqualTo(5UL));
            }
            CollectionAssert.AreEqual(new[] { 4, 4, 4, 4 }, results);
            Assert.That(rules.Appearance(rules.FromCopies(15)).Strong, Is.Zero);
            Assert.That(rules.ActionCopies(11, MutationAction.Sneeze), Is.EqualTo(2));
            Assert.That(rules.ActionCopies(11, MutationAction.SpringTail), Is.EqualTo(1));
            Assert.That(rules.ActionCopies(3, MutationAction.SpringTail), Is.Zero);
        }

        [Test]
        public void OldNineGeneSnapshotsDefaultOnlyTheNewActionsAndKeepPrivateCopies()
        {
            var old = NineTraits();
            var pool = new List<LocusDefinition>(old.Loci) { ActiveGene("Sneeze"), ActiveGene("SpringTail") };
            var rules = new DiploidGenome(pool);
            Assert.That(rules.Loci.Count, Is.EqualTo(11));
            var parent = CreatureRecord.Founder(old).WithMutation(old.FromCopies(603UL));
            string json = JsonUtility.ToJson(CreatureSnapshot.Capture(parent, old));
            CreatureRecord Read(string data) => JsonUtility.FromJson<CreatureSnapshot>(data).Restore(rules);
            Assert.Throws<System.IO.InvalidDataException>(() => Read(json));
            var loaded = Read(json.Replace("\"version\":4", "\"version\":3"));
            Assert.That(rules.PackCopies(loaded.Genes), Is.EqualTo(603UL));
            Assert.That(rules.Express(loaded.Genes).Actions, Is.EqualTo(MutationAction.None));
            var changed = loaded.WithMutation(rules.FromCopies(603UL | (11UL << 18)));
            var restored = Read(JsonUtility.ToJson(CreatureSnapshot.Capture(changed, rules)));
            Assert.That(rules.PackCopies(restored.Genes), Is.EqualTo(rules.PackCopies(changed.Genes)));
            Assert.That(rules.Express(restored.Genes).Actions, Is.EqualTo(MutationAction.Sneeze | MutationAction.SpringTail));
        }

        static DiploidGenome NineTraits()
        {
            var pool = new List<LocusDefinition>(SporePool());
            foreach (var name in new[] { "LongArms", "LongLegs", "LargeHead", "BroadBuild" })
                pool.Add(AssetDatabase.LoadAssetAtPath<LocusDefinition>($"Assets/_Project/Genetics/{name}.asset"));
            return new DiploidGenome(pool, "plyukh-ochre", "grebnik");
        }

        [Test]
        public void ProportionsDoNotAffectAnyOfTheOriginalStatCombinations()
        {
            var rules = NineTraits();
            for (ushort mask = 0; mask < 512; mask++)
            {
                var old = rules.ExpressVisible((ushort)(mask & 31));
                var current = rules.ExpressVisible(mask);
                Assert.That(current.ThrowFactor, Is.EqualTo(old.ThrowFactor));
                Assert.That(current.SprintFactor, Is.EqualTo(old.SprintFactor));
                Assert.That(current.JumpFactor, Is.EqualTo(old.JumpFactor));
                Assert.That(current.DrainFactor, Is.EqualTo(old.DrainFactor));
                Assert.That(current.StaggerFactor, Is.EqualTo(old.StaggerFactor));
                for (int i = 0; i < 4; i++)
                    Assert.That(current.Proportions[i] > 0, Is.EqualTo((mask & (32 << i)) != 0));
            }
        }

        [Test]
        public void ProportionsMigrateOnlyTheFourNewLociAndPreserveBothFamilyBranches()
        {
            var old = new DiploidGenome(SporePool(), "plyukh-ochre", "grebnik");
            var rules = NineTraits();
            var a = CreatureRecord.Founder(old, model: "grebnik");
            var b = CreatureRecord.Founder(old, model: "grebnik");
            var child = a.Offspring(b, old, new Random(2)).WithMutation(old.FromCopies(603));
            child.ConfirmAge(421);
            child.TryExtend();
            var profile = new CreatureProfile();
            profile.Confirm(child);
            var incompatible = profile.Encode(old);
            Assert.Throws<System.IO.InvalidDataException>(() => CreatureProfile.Decode(incompatible, rules));
            var legacy = incompatible.Replace("\"version\":4", "\"version\":2").Replace("\"version\":5", "\"version\":3");
            var active = CreatureProfile.Decode(legacy, rules).Active;
            Assert.That(active.Family.Id, Is.EqualTo(child.Family.Id));
            Assert.That(active.Family.Second.Id, Is.EqualTo(b.Family.Id));
            Assert.That(active.ModelId, Is.EqualTo("grebnik"));
            Assert.That(active.AgeSeconds, Is.EqualTo(421));
            Assert.That(active.ExtensionSeconds, Is.EqualTo(Longevity.Extension));
            Assert.That(rules.PackCopies(active.Genes), Is.EqualTo(603u));
            Assert.That(rules.Express(active.Genes).Proportions, Is.EqualTo(Vector4.zero));
            Assert.Throws<System.IO.InvalidDataException>(() =>
                CreatureProfile.Decode(legacy.Replace("reef-plates", "unknown"), rules));
        }

        [Test]
        public void ProportionsCanBeDrawnInheritedAndSavedIndependently()
        {
            var rules = NineTraits();
            var rng = new Random(244);
            var gametes = rules.Founder();
            var drawn = new HashSet<ushort>();
            for (int i = 0; i < 9; i++)
            {
                Assert.That(rules.TryDraw(gametes, rules.Loci, rng, out var next), Is.True);
                drawn.Add((ushort)(rules.Visible(gametes) ^ rules.Visible(next)));
                gametes = next;
            }
            Assert.That(drawn.Count, Is.EqualTo(9));
            Assert.That(rules.CanDraw(gametes, rules.Loci), Is.False);
            var parent = CreatureRecord.Founder(rules).WithMutation(rules.FromCopies(0x3fc00));
            var child = parent.Offspring(CreatureRecord.Founder(rules), rules, rng);
            var profile = new CreatureProfile();
            profile.Confirm(child);
            var restored = CreatureProfile.Decode(profile.Encode(rules), rules).Active;
            Assert.That(rules.Visible(restored.Genes), Is.EqualTo(480));
            Assert.That(rules.PackCopies(restored.Genes), Is.EqualTo(0x15400u));
            Assert.That(rules.Express(restored.Genes).Proportions, Is.EqualTo(new Vector4(.3f, .16f, .29f, .34f)));
        }

        [Test]
        public void VariationConflictsResolveOnceAndBothCopiesReachGrandchildren()
        {
            var rules = NineTraits();
            var rng = new Random(917);
            var longParent = CreatureRecord.Founder(rules).WithMutation(rules.FromCopies(0x3fc00));
            var shortParent = CreatureRecord.Founder(rules).WithMutation(rules.FromCopies(0x3fc00UL << 32));
            var winners = new int[4];
            var returns = new int[4];
            var founder = CreatureRecord.Founder(rules);
            for (int i = 0; i < 512; i++)
            {
                var child = longParent.Offspring(shortParent, rules, rng);
                var view = rules.Appearance(child.Genes);
                Assert.That(view.Visible, Is.EqualTo(480));
                Assert.That(view.Strong, Is.Zero);
                var profile = new CreatureProfile();
                profile.Confirm(child);
                var restored = CreatureProfile.Decode(profile.Encode(rules), rules).Active;
                Assert.That(restored.Family.First.Id, Is.EqualTo(longParent.Family.Id));
                Assert.That(restored.Family.Second.Id, Is.EqualTo(shortParent.Family.Id));
                Assert.That(rules.Appearance(restored.Genes), Is.EqualTo(view));
                var owner = rules.FromCopies(rules.PackCopies(restored.Genes));
                Assert.That(rules.Appearance(owner), Is.EqualTo(view));
                var descendant = rules.Inherit(owner, founder.Genes, rng);
                var nextView = rules.Appearance(descendant);
                Assert.That(nextView.Visible, Is.EqualTo(480));
                Assert.That(nextView.Strong, Is.Zero);
                for (int j = 0; j < 4; j++)
                {
                    if ((view.Opposite & (32 << j)) != 0) winners[j]++;
                    if (((view.Opposite ^ nextView.Opposite) & (32 << j)) != 0) returns[j]++;
                }
            }
            Assert.That(winners, Is.All.InRange(205, 307));
            Assert.That(returns, Is.All.InRange(205, 307));
        }

        [Test]
        public void VariationFiveLevelsKeepConcealedCopyPrivateAndHaveNoGameplayEffect()
        {
            var rules = NineTraits();
            for (int j = 0; j < 4; ++j)
            {
                var locus = rules.Loci[5 + j];
                Genotype Pair(string x, string y) => rules.Founder().WithAllele(locus.Id, 0, x).WithAllele(locus.Id, 1, y);
                var plus = Pair("A", "a");
                var minus = Pair("a", "B");
                Assert.That(rules.Appearance(Pair("A", "B")), Is.EqualTo(rules.Appearance(plus)));
                Assert.That(rules.Appearance(Pair("B", "A")), Is.EqualTo(rules.Appearance(minus)));
                Assert.That(rules.CanDraw(Pair("B", "A"), new[] { locus }), Is.False);
                var doses = new[] { Pair("B", "B"), minus, rules.Founder(), plus, Pair("A", "A") };
                float previous = -1;
                foreach (var dose in doses)
                {
                    var p = rules.Express(dose);
                    Assert.That(p.Proportions[j], Is.GreaterThan(previous));
                    previous = p.Proportions[j];
                    Assert.That((p.ThrowFactor, p.SprintFactor, p.JumpFactor, p.StaggerFactor, p.DrainFactor),
                        Is.EqualTo((1f, 1f, 1f, 1f, 1f)));
                    var restored = rules.FromCopies(rules.PackCopies(dose));
                    Assert.That(rules.Appearance(restored), Is.EqualTo(rules.Appearance(dose)));
                }
            }
            Assert.That(rules.Appearance(rules.FromCopies(0x3ff)).Strong, Is.Zero);
            Assert.Throws<ArgumentException>(() => rules.FromCopies(1UL << 32));
            Assert.Throws<ArgumentException>(() => rules.FromCopies((1UL << 42) | (1UL << 10)));
        }

        [Test]
        public void VariationSporeChoosesDimensionBeforeDirectionAndNeverStacks()
        {
            var rules = NineTraits();
            var rng = new Random(581);
            var pool = new List<LocusDefinition>(rules.Loci);
            var counts = new int[9];
            var opposite = new int[4];
            var founder = rules.Founder();
            for (int i = 0; i < 9000; i++)
            {
                Assert.That(rules.TryDraw(founder, rules.Loci, rng, out var mutated), Is.True);
                var locus = rules.NewTrait(0, rules.PackCopies(mutated));
                int index = pool.IndexOf(locus);
                counts[index]++;
                var view = rules.Appearance(mutated);
                Assert.That(view.Strong, Is.Zero);
                if (view.Opposite != 0) opposite[index - 5]++;
                Assert.That(rules.CanDraw(mutated, new[] { locus }), Is.False);
            }
            Assert.That(counts, Is.All.InRange(870, 1130));
            Assert.That(opposite, Is.All.InRange(410, 590));
        }

        [Test]
        public void VariationLoadsFormerNineLocusProfileWithoutReplacingTheCreature()
        {
            var rules = NineTraits();
            var body = CreatureRecord.Founder(rules, model: "grebnik").WithMutation(rules.FromCopies(0x15404));
            body.ConfirmAge(73);
            var profile = new CreatureProfile();
            profile.Confirm(body);
            var old = profile.Encode(rules).Replace("\"version\":5", "\"version\":4");
            var restored = CreatureProfile.Decode(old, rules).Active;
            Assert.That(restored.Family.Id, Is.EqualTo(body.Family.Id));
            Assert.That(restored.ModelId, Is.EqualTo("grebnik"));
            Assert.That(restored.AgeSeconds, Is.EqualTo(73));
            Assert.That(rules.PackCopies(restored.Genes), Is.EqualTo(0x15404));
            Assert.That(rules.Express(restored.Genes).Proportions, Is.EqualTo(new Vector4(.30f,.16f,.29f,.34f)));
        }

        static LocusDefinition[] SporePool() =>
            Array.ConvertAll(new[] { "PowerArms", "FanGills", "RoundBelly", "RushFins", "ReefPlates" },
                name => AssetDatabase.LoadAssetAtPath<LocusDefinition>($"Assets/_Project/Genetics/{name}.asset"));

        [Test]
        public void FirstSporeDrawsAllFiveEquallyAndIgnoresDuplicateOrUnknownSlots()
        {
            var pool = SporePool();
            var alternate = new[] { pool[3], pool[4], null, pool[0], pool[1], pool[2], pool[0], Define("other", "A", "a") };
            var rules = new DiploidGenome(pool);
            var founder = rules.Founder();
            var a = new Random(431);
            var b = new Random(431);
            var counts = new int[pool.Length];
            for (int i = 0; i < 10000; ++i)
            {
                Assert.That(rules.TryDraw(founder, pool, a, out var first), Is.True);
                Assert.That(rules.TryDraw(founder, alternate, b, out var second), Is.True);
                ulong copies = rules.PackCopies(first);
                Assert.That(rules.PackCopies(second), Is.EqualTo(copies));
                counts[Array.IndexOf(pool, rules.NewTrait(0, copies))]++;
            }
            Assert.That(rules.PackCopies(founder), Is.Zero);
            Debug.Log($"[Spores] 10000 first draws in pool order = {string.Join(", ", counts)}");
            Assert.That(counts, Is.All.InRange(1800, 2200));
        }

        [Test]
        public void FiveDrawsStackOnceInAnyOrderAndExhaustionDoesNotRoll()
        {
            var pool = SporePool();
            var rules = new DiploidGenome(pool);
            for (int seed = 0; seed < 32; ++seed)
            {
                var rng = new Random(seed);
                var expected = new Random(seed);
                var current = rules.Founder();
                var seen = new HashSet<LocusDefinition>();
                for (int remaining = pool.Length; remaining > 0; --remaining)
                {
                    expected.Next(remaining);
                    Assert.That(rules.CanDraw(current, pool), Is.True);
                    Assert.That(rules.TryDraw(current, pool, rng, out var next), Is.True);
                    Assert.That(seen.Add(rules.NewTrait(rules.PackCopies(current), rules.PackCopies(next))), Is.True);
                    current = next;
                }
                Assert.That(rules.CanDraw(current, pool), Is.False);
                Assert.That(rules.CanDraw(rules.FromCopies(0x3ff), pool), Is.False);
                Assert.That(rules.TryDraw(current, pool, rng, out var unchanged), Is.False);
                Assert.That(unchanged, Is.SameAs(current));
                Assert.That(rng.Next(), Is.EqualTo(expected.Next()));
                var result = rules.Express(current);
                Assert.That(result.SprintFactor, Is.EqualTo(1f));
                Assert.That(result.JumpFactor, Is.EqualTo(0.975f).Within(0.001f));
                Assert.That(result.ThrowFactor, Is.EqualTo(1.5f));
                Assert.That(result.DrainFactor, Is.EqualTo(0.6f));
                Assert.That(result.StaggerFactor, Is.EqualTo(0.35f));
            }
        }

        [Test]
        public void AuthoredTraitsExpressOnceAndMaskARecessiveCopy()
        {
            LocusDefinition Read(string name) =>
                AssetDatabase.LoadAssetAtPath<LocusDefinition>($"Assets/_Project/Genetics/{name}.asset");
            var arms = Read("PowerArms");
            var gills = Read("FanGills");
            var belly = Read("RoundBelly");
            var rules = new DiploidGenome(new[] { arms, gills, belly });
            var original = rules.Founder();
            Assert.That(rules.Express(original).ThrowFactor, Is.EqualTo(1f));
            Assert.That(rules.TryMutate(original, arms, out var carrier), Is.True);
            Assert.That(carrier.TryGetAlleles(arms.Id, out var pair), Is.True);
            Assert.That(pair, Is.EqualTo(new[] { "A", "a" }));
            Assert.That(rules.TryMutate(carrier, arms, out var both), Is.True);
            Assert.That(rules.TryMutate(both, arms, out var unchanged), Is.False);
            Assert.That(unchanged, Is.SameAs(both));
            Assert.That(rules.Express(carrier), Is.EqualTo(rules.Express(both)));
            Assert.That(rules.Express(carrier).Forearms, Is.EqualTo(1f));
            Assert.That(rules.Express(carrier).ThrowFactor, Is.EqualTo(1.5f));
            Assert.That(rules.TryMutate(carrier, belly, out var round), Is.True);
            Assert.That(rules.TryMutate(round, gills, out var full), Is.True);
            var reordered = new DiploidGenome(new[] { belly, gills, arms });
            Assert.That(reordered.Express(full), Is.EqualTo(rules.Express(full)));
            Assert.That(rules.Express(full).Girth, Is.GreaterThan(0f));
            Assert.That(rules.Express(full).GillFan, Is.GreaterThan(0f));
            Assert.That(rules.Express(full).ThrowFactor, Is.EqualTo(1.5f));
            Assert.That(rules.Express(carrier).Girth, Is.Zero);
            var random = new Random(56);
            for (int i = 0; i < 40; ++i)
            {
                var child = rules.Inherit(carrier, carrier, random);
                if (rules.PackCopies(child) != 0) continue;
                Assert.That(rules.Express(child).Forearms, Is.Zero);
                Assert.That(rules.Express(child).ThrowFactor, Is.EqualTo(1f));
                return;
            }
            Assert.Fail("Two carriers should have produced an unexpressed child in this seed.");
        }

        [Test]
        public void RejectsUnknownAlleleAndEmptyCopies()
        {
            var locus = Define("first", "A", "a");
            Assert.Throws<ArgumentException>(() => Make(locus, "unknown"));
            Assert.Throws<ArgumentException>(() => Make(locus));
        }

        [Test]
        public void RejectsDifferentAssetsUsingTheSameLocusId()
        {
            var first = Define("duplicate", "A");
            var second = Define("duplicate", "B");
            Assert.Throws<ArgumentException>(() => new Genotype(new (LocusDefinition, IReadOnlyList<string>)[]
            {
                (first, new[] { "A" }),
                (second, new[] { "B" })
            }));
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.Throws<InvalidOperationException>(() => Make(Define("", "A"), "A"));
            Assert.Throws<InvalidOperationException>(() => Make(Define("empty"), "A"));
            Assert.Throws<InvalidOperationException>(() => Make(Define("duplicate", "A", "A"), "A"));
            Assert.Throws<InvalidOperationException>(() => Make(Define("invalid", " A"), "A"));
        }

        LocusDefinition Define(string id, params string[] alleleIds)
        {
            var definition = ScriptableObject.CreateInstance<LocusDefinition>();
            _definitions.Add(definition);
            using var serialized = new SerializedObject(definition);
            serialized.FindProperty("id").stringValue = id;
            var alleles = serialized.FindProperty("alleleIds");
            alleles.arraySize = alleleIds.Length;
            for (int i = 0; i < alleleIds.Length; i++)
                alleles.GetArrayElementAtIndex(i).stringValue = alleleIds[i];

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        static Genotype Make(LocusDefinition definition, params string[] copies) =>
            new(new (LocusDefinition, IReadOnlyList<string>)[] { (definition, copies) });
    }
}
