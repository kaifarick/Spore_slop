using System;
using System.Collections.Generic;
using System.Linq;

namespace SporeSlop.Genetics
{
    // Three public masks. A mixed pair looks exactly like a single copy of its winner.
    public readonly struct BodyExpression
    {
        public readonly ushort Visible, Opposite, Strong;
        public BodyExpression(ushort visible, ushort opposite = 0, ushort strong = 0)
        {
            Visible = visible;
            Opposite = opposite;
            Strong = strong;
        }
    }

    // One shared set of rules for founders, mutations and offspring. Never use Unity's global RNG.
    public sealed class DiploidGenome
    {
        readonly LocusDefinition[] _loci;
        public IReadOnlyList<LocusDefinition> Loci => _loci;
        readonly string[] _models;
        public bool Supports(string model) => Array.IndexOf(_models, model) >= 0;

        public ushort VisibleBit(LocusDefinition trait)
        {
            int index = Array.IndexOf(_loci, trait);
            if (index < 0) throw new ArgumentException("Unknown mutation module.", nameof(trait));
            return (ushort)(1 << index);
        }

        // Paused action loci retain their slots, copies and inheritance. Only
        // new acquisition and expression depend on the rules of this run.
        public bool ActiveMutations { get; }
        bool Enabled(LocusDefinition locus) => ActiveMutations || locus.Action == MutationAction.None;

        public DiploidGenome(IEnumerable<LocusDefinition> loci, params string[] models)
            : this(loci, true, models) { }

        public DiploidGenome(IEnumerable<LocusDefinition> loci, bool activeMutations, params string[] models)
        {
            ActiveMutations = activeMutations;
            _models = models.Length == 0 ? new[] { CreatureRecord.DefaultModel } : models.ToArray();
            if (!Supports(CreatureRecord.DefaultModel) || _models.Distinct().Count() != _models.Length ||
                _models.Any(id => string.IsNullOrEmpty(id) || id.Length > 29 ||
                    id.Any(c => !(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))))
                throw new ArgumentException("Expected unique short model IDs including the original body.", nameof(models));
            _loci = loci.OrderBy(x => x.Id, StringComparer.Ordinal).ToArray();
            if (_loci.Length is < 1 or > 16)
                throw new ArgumentException("The private snapshot supports 1–16 pairs.", nameof(loci));
            for (int i = 0; i < _loci.Length; ++i)
            {
                _loci[i].ValidatePair();
                if (i > 0 && _loci[i - 1].Id == _loci[i].Id)
                    throw new ArgumentException("Duplicate locus ID.", nameof(loci));
            }
        }

        public Genotype Founder() => FromCopies(0);

        // A pool is a set. Inspector order and duplicate slots must not bias the draw.
        bool Eligible(Genotype original, LocusDefinition locus, IReadOnlyList<LocusDefinition> pool)
        {
            if (!Enabled(locus)) return false;
            var pair = original.Pair(locus);
            if (pair[0] != locus.Recessive || pair[1] != locus.Recessive)
                return false;
            for (int i = 0; i < pool.Count; ++i)
                if (pool[i] == locus)
                    return true;
            return false;
        }

        public bool CanDraw(Genotype original, IReadOnlyList<LocusDefinition> pool)
        {
            foreach (var locus in _loci)
                if (Eligible(original, locus, pool))
                    return true;
            return false;
        }

        public bool CanMutate(Genotype original, LocusDefinition locus)
        {
            if (locus == null || !Enabled(locus) || Array.IndexOf(_loci, locus) < 0)
                return false;
            var pair = original.Pair(locus);
            if (locus.Action != MutationAction.None)
                return pair[0] == locus.Recessive && pair[1] == locus.Recessive;
            return pair[0] == locus.Recessive || pair[1] == locus.Recessive;
        }

        public bool TryDraw(Genotype original, IReadOnlyList<LocusDefinition> pool, Random random, out Genotype changed)
        {
            var choices = new List<LocusDefinition>(_loci.Length);
            foreach (var locus in _loci)
                if (Eligible(original, locus, pool))
                    choices.Add(locus);
            changed = original;
            if (choices.Count == 0) return false;
            var selected = choices[random.Next(choices.Count)];
            // Roll the direction only after choosing the locus, keeping all nine equally likely.
            var allele = selected.Dimension != Proportion.None && random.Next(2) == 1
                ? selected.Opposite : selected.Dominant;
            changed = original.WithAllele(selected.Id, 0, allele);
            return true;
        }

        public int ActionCopies(ulong bits, MutationAction action)
        {
            if (action == MutationAction.None) return 0;
            foreach (var locus in _loci)
            {
                if (locus.Action == action)
                    return (int)((bits & 1UL) + ((bits >> 1) & 1UL));
                bits >>= 2;
            }
            return 0;
        }

        public LocusDefinition NewTrait(ulong before, ulong after)
        {
            uint previous = (uint)(before | (before >> 32));
            uint current = (uint)(after | (after >> 32));
            foreach (var locus in _loci)
            {
                if ((previous & 3u) == 0 && (current & 3u) != 0)
                    return locus;
                previous >>= 2;
                current >>= 2;
            }
            return null;
        }

        public Genotype Inherit(Genotype first, Genotype second, Random random)
        {
            var entries = new List<(LocusDefinition, IReadOnlyList<string>)>(_loci.Length);
            foreach (var locus in _loci)
            {
                string a = first.Pair(locus)[random.Next(2)], b = second.Pair(locus)[random.Next(2)];
                // For opposing variants only, store the winner first. This order survives
                // egg selection, rebirth and profile reload. Parent order lives in Lineage.
                if (a != b && a != locus.Recessive && b != locus.Recessive && random.Next(2) == 1)
                    (a, b) = (b, a);
                entries.Add((locus, new[] { a, b }));
            }
            return new Genotype(entries);
        }

        public bool TryMutate(Genotype original, LocusDefinition locus, out Genotype changed)
        {
            changed = original;
            if (!CanMutate(original, locus)) return false;
            var pair = original.Pair(locus);
            for (int i = 0; i < 2; i++)
            {
                if (pair[i] != locus.Recessive)
                    continue;
                changed = original.WithAllele(locus.Id, i, locus.Dominant);
                return true;
            }
            return false;
        }

        public BodyExpression Appearance(Genotype genotype)
        {
            ushort visible = 0, opposite = 0, strong = 0;
            for (int i = 0; i < _loci.Length; ++i)
            {
                var locus = _loci[i];
                if (!Enabled(locus)) continue;
                var pair = genotype.Pair(locus);
                var winner = pair[0] == locus.Recessive ? pair[1] : pair[0];
                if (winner == locus.Recessive) continue;
                ushort bit = (ushort)(1 << i);
                visible |= bit;
                if (locus.Dimension == Proportion.None) continue;
                if (winner == locus.Opposite) opposite |= bit;
                if (pair[0] == pair[1]) strong |= bit;
            }
            return new BodyExpression(visible, opposite, strong);
        }

        public ushort Visible(Genotype genotype) => Appearance(genotype).Visible;
        public Phenotype Express(Genotype genotype) => Resolve(Appearance(genotype));
        public Phenotype ExpressVisible(ushort mask) => Resolve(new BodyExpression(mask));

        public Phenotype Resolve(BodyExpression expression)
        {
            ushort mask = expression.Visible;
            MutationAction actions = MutationAction.None;
            float arms = 0f, gills = 0f, body = 0f, fins = 0f, plates = 0f;
            var size = UnityEngine.Vector4.zero;
            float toss = 1f, sprint = 1f, jump = 1f, drain = 1f, stagger = 1f;
            for (int i = 0; i < _loci.Length; ++i)
            {
                if ((mask & (1 << i)) == 0) continue;
                var locus = _loci[i];
                if (!Enabled(locus)) continue;
                if (locus.Dimension != Proportion.None)
                {
                    bool inverse = (expression.Opposite & (1 << i)) != 0;
                    bool strong = (expression.Strong & (1 << i)) != 0;
                    size[(int)locus.Dimension - 1] += locus.Delta(inverse, strong);
                    continue; // Proportions never participate in gameplay multipliers.
                }
                actions |= locus.Action;
                arms = Math.Max(arms, locus.Forearms);
                gills = Math.Max(gills, locus.GillFan);
                body = Math.Max(body, locus.Girth);
                fins = Math.Max(fins, locus.Fins);
                plates = Math.Max(plates, locus.Plates);
                toss *= locus.ThrowFactor;
                sprint *= locus.SprintFactor;
                jump *= locus.JumpFactor;
                drain *= locus.DrainFactor;
                stagger *= locus.StaggerFactor;
            }
            // Additive changes are bounded once, after all expressed loci have contributed.
            size.x = Math.Clamp(size.x, -.32f, .45f);
            size.y = Math.Clamp(size.y, -.21f, .25f);
            size.z = Math.Clamp(size.z, -.32f, .42f);
            size.w = Math.Clamp(size.w, -.31f, .48f);
            return new Phenotype(size, arms, gills, body, fins, plates, Math.Clamp(toss, 0.5f, 2f),
                Math.Clamp(sprint, 0.5f, 1.5f), Math.Clamp(jump, 0.5f, 1.5f),
                Math.Clamp(drain, 0.5f, 2f), Math.Clamp(stagger, 0.25f, 1.5f), actions);
        }

        // The low 32 bits keep the original two primary flags per locus. The high
        // 32 mirror the same slots for opposite variants. Both clear means founder.
        public ulong PackCopies(Genotype genotype)
        {
            ulong result = 0;
            int shift = 0;
            foreach (var locus in _loci)
                foreach (string allele in genotype.Pair(locus))
                {
                    if (allele == locus.Dominant)
                        result |= 1UL << shift;
                    else if (allele == locus.Opposite)
                        result |= 1UL << (shift + 32);
                    shift++;
                }
            return result;
        }

        public Genotype FromCopies(ulong bits)
        {
            var entries = new List<(LocusDefinition, IReadOnlyList<string>)>(_loci.Length);
            foreach (var locus in _loci)
            {
                string Read(ulong bit)
                {
                    if ((bits & (bit << 32)) == 0)
                        return (bits & bit) == 0 ? locus.Recessive : locus.Dominant;
                    if ((bits & bit) != 0 || locus.Dimension == Proportion.None)
                        throw new ArgumentException("Invalid private allele flags.", nameof(bits));
                    return locus.Opposite;
                }
                entries.Add((locus, new[] { Read(1), Read(2) }));
                bits >>= 2;
            }
            return new Genotype(entries);
        }
    }

    public readonly struct Phenotype
    {
        // Fractional deltas, in Proportion order (arms, legs, head, torso).
        public readonly UnityEngine.Vector4 Proportions;
        public readonly MutationAction Actions;
        public readonly float Forearms, GillFan, Girth, Fins, Plates;
        public readonly float ThrowFactor, SprintFactor, JumpFactor, DrainFactor, StaggerFactor;

        internal Phenotype(UnityEngine.Vector4 proportions, float forearms, float gillFan, float girth, float fins, float plates,
            float throwFactor, float sprintFactor, float jumpFactor, float drainFactor, float staggerFactor, MutationAction actions)
        {
            Actions = actions;
            Proportions = proportions;
            Forearms = forearms;
            GillFan = gillFan;
            Girth = girth;
            Fins = fins;
            Plates = plates;
            ThrowFactor = throwFactor;
            SprintFactor = sprintFactor;
            JumpFactor = jumpFactor;
            DrainFactor = drainFactor;
            StaggerFactor = staggerFactor;
        }
    }
}
