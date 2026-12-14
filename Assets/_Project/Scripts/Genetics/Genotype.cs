using System;
using System.Collections.Generic;

namespace SporeSlop.Genetics
{
    /// <summary>One creature's allele copies, indexed by stable locus ID.</summary>
    public sealed class Genotype
    {
        readonly Dictionary<string, IReadOnlyList<string>> _allelesByLocus = new(StringComparer.Ordinal);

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

                if (!_allelesByLocus.TryAdd(definition.Id, Array.AsReadOnly(copies)))
                    throw new ArgumentException($"Locus '{definition.Id}' appears more than once in the genotype.", nameof(loci));
            }
        }

        public bool TryGetAlleles(string locusId, out IReadOnlyList<string> alleles) =>
            _allelesByLocus.TryGetValue(locusId, out alleles);
    }
}
