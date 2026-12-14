using System;
using System.Collections.Generic;
using UnityEngine;

namespace SporeSlop.Genetics
{
    [CreateAssetMenu(menuName = "SporeSlop/Genetics/Locus")]
    public sealed class LocusDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable ID used by genotypes. Keep it when renaming the asset.")]
        string id;

        [SerializeField, Tooltip("Valid allele IDs for this locus.")]
        string[] alleleIds = Array.Empty<string>();

        public string Id => id;

        internal HashSet<string> ValidateAlleles()
        {
            if (!IsValidId(id))
                throw new InvalidOperationException($"Locus asset '{name}' needs a stable ID without surrounding whitespace.");

            var alleles = new HashSet<string>(StringComparer.Ordinal);
            foreach (string alleleId in alleleIds)
            {
                if (!IsValidId(alleleId) || !alleles.Add(alleleId))
                    throw new InvalidOperationException($"Locus '{id}' has an invalid or duplicate allele ID: '{alleleId}'.");
            }

            if (alleles.Count == 0)
                throw new InvalidOperationException($"Locus '{id}' needs at least one allele.");

            return alleles;
        }

        static bool IsValidId(string value) =>
            !string.IsNullOrWhiteSpace(value) && value.Length == value.Trim().Length;
    }
}
