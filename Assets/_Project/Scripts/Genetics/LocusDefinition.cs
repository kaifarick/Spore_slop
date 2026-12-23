using System;
using System.Collections.Generic;
using UnityEngine;

namespace SporeSlop.Genetics
{
    [Flags]
    public enum MutationAction : byte { None = 0, Sneeze = 1, SpringTail = 2 }

    public enum Proportion { None, ArmLength, LegLength, HeadSize, Build }

    [CreateAssetMenu(menuName = "SporeSlop/Genetics/Locus")]
    public sealed class LocusDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Stable ID used by genotypes. Keep it when renaming the asset.")]
        string id;

        [SerializeField, Tooltip("Primary, founder, then opposite (proportions only).")]
        string[] alleleIds = Array.Empty<string>();

        [Header("Owner feedback")]
        [SerializeField] string displayName;
        [SerializeField] string description;
        [SerializeField] MutationAction action;
        public MutationAction Action => action;

        [Header("Pose and sound when expressed (geometry belongs to each form)")]
        [SerializeField, Range(0f, 1f)] float forearms;
        [SerializeField, Range(0f, 1f)] float gillFan;
        [SerializeField, Range(0f, 1f)] float girth;
        [SerializeField, Range(0f, 1f)] float fins;
        [SerializeField, Range(0f, 1f)] float plates;

        [Header("Shared humanoid proportions")]
        [SerializeField] Proportion proportion;
        [SerializeField, Range(0f, .5f)] float sizeDelta;
        [SerializeField, Range(0f, .5f)] float strongDelta;
        [SerializeField, Range(-.4f, 0f)] float oppositeDelta, strongOppositeDelta;
        [SerializeField] string oppositeName, oppositeDescription;
        public string OppositeName => oppositeName;
        public string OppositeDescription => oppositeDescription;
        internal float Delta(bool opposite, bool strong) => opposite
            ? (strong ? strongOppositeDelta : oppositeDelta)
            : (strong ? strongDelta : sizeDelta);
        public Proportion Dimension => proportion;
        public float SizeDelta => sizeDelta;

        [Header("Multipliers on the authored player")]
        [SerializeField, Range(0.5f, 2f)] float throwFactor = 1f;
        [SerializeField, Range(0.5f, 1.5f)] float sprintFactor = 1f;
        [SerializeField, Range(0.5f, 1.5f)] float jumpFactor = 1f;
        [SerializeField, Range(0.5f, 2f)] float drainFactor = 1f;
        [SerializeField, Range(0.25f, 1.5f)] float staggerFactor = 1f;

        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string Description => description;
        public float Forearms => forearms;
        public float GillFan => gillFan;
        public float Girth => girth;
        public float Fins => fins;
        public float Plates => plates;
        public float ThrowFactor => throwFactor;
        public float SprintFactor => sprintFactor;
        public float JumpFactor => jumpFactor;
        public float DrainFactor => drainFactor;
        public float StaggerFactor => staggerFactor;
        public string Dominant => alleleIds[0];
        public string Recessive => alleleIds[1];

        public string Opposite => Dimension == Proportion.None ? null : alleleIds[2];

        internal void ValidatePair()
        {
            bool shape = Dimension != Proportion.None;
            if (action != MutationAction.None && (shape || action is not (MutationAction.Sneeze or MutationAction.SpringTail)))
                throw new InvalidOperationException($"Expected one action on a binary locus '{id}'.");
            if (ValidateAlleles().Count != (shape ? 3 : 2))
                throw new InvalidOperationException($"Incorrect variant count for '{id}'.");
            if (shape && !(strongOppositeDelta < oppositeDelta && oppositeDelta < 0 &&
                           sizeDelta > 0 && strongDelta > sizeDelta))
                throw new InvalidOperationException($"Expected two increasing strengths in both directions for '{id}'.");
        }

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
