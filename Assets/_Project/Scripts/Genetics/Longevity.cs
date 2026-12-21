using System;

namespace SporeSlop.Genetics
{
    // An additive pair, independent of the dominant/recessive spore loci.
    // Zero is also the neutral value for individuals created before aging.
    public readonly struct Longevity
    {
        public const int BaseSeconds = 120 * 60;
        public const int Extension = BaseSeconds / 4;
        public int First { get; }
        public int Second { get; }
        public int NaturalSeconds => BaseSeconds + (First + Second) * (BaseSeconds / 10);

        public Longevity(int first, int second)
        {
            if (first is < -1 or > 1 || second is < -1 or > 1)
                throw new ArgumentException("Unknown longevity allele.");
            First = first;
            Second = second;
        }

        public static Longevity Draw(Random random) => new(random.Next(-1, 2), random.Next(-1, 2));
        int Sample(Random random) => random.Next(2) == 0 ? First : Second;

        public Longevity Inherit(Longevity other, Random random) => new(Sample(random), other.Sample(random));
    }
}
