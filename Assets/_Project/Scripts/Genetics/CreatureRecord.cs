using System;

namespace SporeSlop.Genetics
{
    // Ancestry can outlive a player or be handed on without retaining any ancestor's private alleles.
    public sealed class Lineage
    {
        public Guid Id { get; } = Guid.NewGuid();
        public int Generation { get; }
        public Lineage First { get; }
        public Lineage Second { get; }

        internal Lineage() => Generation = 1;

        internal Lineage(Guid id, Lineage first, Lineage second)
        {
            Id = id;
            First = first;
            Second = second;
            Generation = first == null ? 1 : checked(Math.Max(first.Generation, second.Generation) + 1);
        }

        internal Lineage(Lineage first, Lineage second) : this(Guid.NewGuid(), first, second) { }
    }

    // Only the simulation owns these records. The network view publishes a separate phenotype.
    public sealed class CreatureRecord
    {
        public const string DefaultModel = "plyukh-ochre";
        public string ModelId { get; }
        public Lineage Family { get; }
        public Genotype Genes { get; }

        // Both belong to this body, independently of any inherited longevity trait.
        public double AgeSeconds { get; private set; }

        // Absolute host time for this body. Duplicate or older confirmations cannot
        // advance it twice or rewind it.
        public void ConfirmAge(double elapsed)
        {
            if (!double.IsFinite(elapsed) || elapsed < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            AgeSeconds = Math.Max(AgeSeconds, elapsed);
        }

        public double ExtensionSeconds { get; private set; }
        public Longevity Longevity { get; }
        public double LifespanSeconds => Longevity.NaturalSeconds + ExtensionSeconds;
        public bool CanExtend => AgeSeconds < LifespanSeconds && ExtensionSeconds == 0;

        public bool TryExtend()
        {
            if (!CanExtend) return false;
            ExtensionSeconds = Longevity.Extension;
            return true;
        }

        internal CreatureRecord(Lineage family, Genotype genes, double ageSeconds = 0, double extensionSeconds = 0,
            Longevity longevity = default, string model = DefaultModel)
        {
            ModelId = model;
            Family = family;
            Longevity = longevity;
            AgeSeconds = ageSeconds;
            ExtensionSeconds = extensionSeconds;
            Genes = genes ?? throw new ArgumentNullException(nameof(genes));
        }

        public static CreatureRecord Founder(DiploidGenome rules, Longevity longevity = default, string model = DefaultModel)
        {
            if (!rules.Supports(model)) throw new ArgumentException("Unknown founder model.", nameof(model));
            return new CreatureRecord(new Lineage(), rules.Founder(), longevity: longevity, model: model);
        }

        public CreatureRecord WithMutation(Genotype changed) => new(Family, changed, AgeSeconds, ExtensionSeconds, Longevity, ModelId);

        public CreatureRecord Offspring(CreatureRecord other, DiploidGenome rules, Random random)
        {
            if (other == null || Family.Id == other.Family.Id)
                throw new ArgumentException("Two distinct individuals are required.", nameof(other));
            return new CreatureRecord(new Lineage(Family, other.Family), rules.Inherit(Genes, other.Genes, random),
                longevity: Longevity.Inherit(other.Longevity, random),
                model: ModelId == other.ModelId || random.Next(2) == 0 ? ModelId : other.ModelId);
        }
    }
}
