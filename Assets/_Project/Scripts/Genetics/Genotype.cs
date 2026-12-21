using System;
using System.Collections.Generic;

namespace SporeSlop.Genetics
{
    /// <summary>One creature's allele copies, indexed by stable locus ID.</summary>
    public sealed class Genotype
    {
        readonly Dictionary<string, (LocusDefinition Definition, IReadOnlyList<string> Copies)> _loci =
            new(StringComparer.Ordinal);

        public Genotype(IEnumerable<(LocusDefinition Definition, IReadOnlyList<string> Alleles)> loci)
        {
            foreach (var (definition, alleles) in loci)
            {
                if (definition == null)
                    throw new ArgumentException("Each genotype entry must reference a locus definition.", nameof(loci));
                if (alleles == null || alleles.Count == 0)
                    throw new ArgumentException($"No allele copies were supplied for '{definition.Id}'.", nameof(loci));

                var allowed = definition.ValidateAlleles();
                var copies = new string[alleles.Count];
                for (int i = 0; i < copies.Length; i++)
                {
                    if (!allowed.Contains(alleles[i]))
                        throw new ArgumentException($"Allele '{alleles[i]}' is invalid for locus '{definition.Id}'.", nameof(loci));

                    copies[i] = alleles[i];
                }

                if (!_loci.TryAdd(definition.Id, (definition, Array.AsReadOnly(copies))))
                    throw new ArgumentException($"Locus '{definition.Id}' appears more than once in the genotype.", nameof(loci));
            }
        }

        public bool TryGetAlleles(string locusId, out IReadOnlyList<string> alleles)
        {
            bool found = _loci.TryGetValue(locusId, out var locus);
            alleles = locus.Copies;
            return found;
        }

        internal IReadOnlyList<string> Pair(LocusDefinition definition)
        {
            if (!_loci.TryGetValue(definition.Id, out var locus) || locus.Definition != definition ||
                locus.Copies.Count != 2)
                throw new ArgumentException("Expected two copies from the configured locus.", nameof(definition));
            return locus.Copies;
        }

        // Changes are snapshots. A later mutation cannot rewrite an earlier sample.
        public Genotype WithAllele(string locusId, int copyIndex, string allele)
        {
            if (!TryGetAlleles(locusId, out var current))
                throw new ArgumentException("Expected an existing locus.", nameof(locusId));
            if ((uint)copyIndex >= current.Count)
                throw new ArgumentOutOfRangeException(nameof(copyIndex));

            var edited = new List<string>(current) { [copyIndex] = allele };
            var entries = new List<(LocusDefinition, IReadOnlyList<string>)>(_loci.Count);
            foreach (var (id, locus) in _loci)
                entries.Add((locus.Definition, id == locusId ? edited : locus.Copies));
            return new Genotype(entries);
        }
    }
}
