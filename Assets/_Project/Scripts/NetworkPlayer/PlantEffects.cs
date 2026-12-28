using UnityEngine;

namespace SporeSlop.NetworkPlay
{
    // One small pool for the whole shore, separate from edible or genetic spores.
    internal sealed class PlantEffects
    {
        readonly GameObject _emitter;
        readonly ParticleSystem _dust;
        readonly AudioSource _leaves;
        readonly Mesh _grain;

        internal PlantEffects(MeshFilter flowers, AudioClip clip)
        {
            _emitter = new GameObject("Loose pollen");
            _emitter.transform.SetParent(flowers.transform.parent, false);
            _leaves = _emitter.AddComponent<AudioSource>();
            _leaves.clip = clip;
            _leaves.spatialBlend = 1f;
            _leaves.minDistance = 2f;
            _leaves.maxDistance = 12f;
            _leaves.rolloffMode = AudioRolloffMode.Linear;
            _leaves.dopplerLevel = 0f;
            _dust = _emitter.AddComponent<ParticleSystem>();
            _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _dust.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 56;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.gravityModifier = .32f;
            var emission = _dust.emission;
            emission.enabled = false;
            var shape = _dust.shape;
            shape.enabled = false;
            var size = _dust.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var gold = new Vector2(.8125f, .4375f);
            _grain = new Mesh
            {
                name = "Pollen grain",
                vertices = new[] { Vector3.up, Vector3.left, Vector3.forward, Vector3.right, Vector3.back, Vector3.down },
                uv = new[] { gold, gold, gold, gold, gold, gold },
                triangles = new[] { 0,1,2, 0,2,3, 0,3,4, 0,4,1, 5,2,1, 5,3,2, 5,4,3, 5,1,4 }
            };
            _grain.RecalculateNormals();
            var view = _dust.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Mesh;
            view.mesh = _grain;
            view.sharedMaterial = flowers.GetComponent<Renderer>().sharedMaterial;
            _dust.Play();
        }

        internal void Play(Vector3 at, float strength)
        {
            _leaves.transform.position = at;
            _leaves.pitch = Mathf.Lerp(1.38f, 1.02f, strength);
            _leaves.volume = Mathf.Lerp(.08f, .38f, strength);
            _leaves.Play();
        }

        internal void Scatter(Vector3 at, Vector3 heading, float strength)
        {
            for (int i = 0; i < 6; i++)
            {
                float phase = i * 2.4f;
                var drift = new Vector3(Mathf.Cos(phase), 0f, Mathf.Sin(phase));
                _dust.Emit(new ParticleSystem.EmitParams
                {
                    position = at + drift * .07f,
                    velocity = heading * strength * (1f + .12f * i) + drift * .6f + Vector3.up * (.65f + .17f * i),
                    startLifetime = .7f + .08f * i,
                    startSize = .032f + i * .006f
                }, 1);
            }
        }

        internal void Clear()
        {
            _dust.Clear();
            _leaves.Stop();
        }

        internal void Release()
        {
            Object.Destroy(_emitter);
            Object.Destroy(_grain);
        }
    }
}
