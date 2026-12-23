using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SporeSlop.Genetics
{
    // One playable body, with parent links only for ancestors. No client IDs or scene references.
    [Serializable]
    public sealed class CreatureSnapshot
    {
        [Serializable]
        sealed class Pair
        {
            public string locus, first, second;
        }

        [Serializable]
        internal sealed class Node
        {
            public string id, first, second;
        }

        [SerializeField] int version;
        [SerializeField] string model;
        [SerializeField] Pair[] genes;
        [SerializeField] Node[] family;
        [SerializeField] double ageSeconds, extensionSeconds;
        [SerializeField] int longevityFirst, longevitySecond;

        public static CreatureSnapshot Capture(CreatureRecord record, DiploidGenome rules)
        {
            var pairs = new Pair[rules.Loci.Count];
            for (int i = 0; i < pairs.Length; i++)
            {
                var locus = rules.Loci[i];
                var copies = record.Genes.Pair(locus);
                pairs[i] = new Pair { locus = locus.Id, first = copies[0], second = copies[1] };
            }
            return new CreatureSnapshot
            {
                version = 4, model = record.ModelId, genes = pairs, family = Flatten(record.Family),
                ageSeconds = record.AgeSeconds, extensionSeconds = record.ExtensionSeconds,
                longevityFirst = record.Longevity.First, longevitySecond = record.Longevity.Second
            };
        }

        public CreatureRecord Restore(DiploidGenome rules)
        {
            if (!rules.Supports(model)) throw new NotSupportedException("Unsupported creature model.");
            if (version is not (1 or 2 or 3 or 4) || genes == null ||
                !double.IsFinite(ageSeconds) || ageSeconds < 0 ||
                !double.IsFinite(extensionSeconds) || extensionSeconds < 0 || extensionSeconds > Longevity.Extension)
                throw new InvalidDataException("Invalid body or unsupported profile version.");

            var pairs = new Dictionary<string, Pair>(StringComparer.Ordinal);
            foreach (var pair in genes)
                if (pair == null || string.IsNullOrEmpty(pair.locus) || !pairs.TryAdd(pair.locus, pair))
                    throw new InvalidDataException("Duplicate or missing locus.");
            var loci = new List<(LocusDefinition, IReadOnlyList<string>)>();
            foreach (var definition in rules.Loci)
            {
                if (!pairs.Remove(definition.Id, out var pair))
                {
                    // Default only loci introduced after the snapshot was written.
                    bool introducedLater = definition.Id switch
                    {
                        "stretch-arms" or "stride-legs" or "wide-head" or "wide-trunk" => version < 3,
                        "wind-sneeze" or "wound-tail" => version < 4,
                        _ => false
                    };
                    if (!introducedLater)
                        throw new InvalidDataException("Incompatible loci.");
                    pair = new Pair { first = definition.Recessive, second = definition.Recessive };
                }
                loci.Add((definition, new[] { pair.first, pair.second }));
            }
            if (pairs.Count != 0) throw new InvalidDataException("Unknown locus in profile.");
            var longevity = version == 1 ? default : new Longevity(longevityFirst, longevitySecond);
            return new CreatureRecord(Rebuild(family), new Genotype(loci), ageSeconds, extensionSeconds, longevity, model);
        }

        // Iterative postorder keeps shared ancestors unique, even for long, interrelated lines.
        internal static Node[] Flatten(Lineage root)
        {
            var nodes = new List<Node>();
            var seen = new HashSet<Guid>();
            var stack = new Stack<Lineage>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var current = stack.Peek();
                if (current.First != null && !seen.Contains(current.First.Id))
                    stack.Push(current.First);
                else if (current.Second != null && !seen.Contains(current.Second.Id))
                    stack.Push(current.Second);
                else
                {
                    stack.Pop();
                    if (seen.Add(current.Id))
                        nodes.Add(new Node
                        {
                            id = current.Id.ToString("N"),
                            first = current.First?.Id.ToString("N"),
                            second = current.Second?.Id.ToString("N")
                        });
                }
            }
            return nodes.ToArray();
        }

        internal static Lineage Rebuild(Node[] nodes)
        {
            if (nodes == null || nodes.Length == 0)
                throw new InvalidDataException("Missing lineage.");
            var people = new Dictionary<Guid, Lineage>();
            var roots = new HashSet<Guid>();
            Lineage last = null;
            foreach (var node in nodes)
            {
                if (node == null || !Guid.TryParseExact(node.id, "N", out var id) ||
                    id == Guid.Empty || people.ContainsKey(id))
                    throw new InvalidDataException("Invalid or duplicate creature ID.");
                Lineage first = null, second = null;
                if (!string.IsNullOrEmpty(node.first) || !string.IsNullOrEmpty(node.second))
                {
                    // Both parents must already exist. Forward references and cycles are invalid.
                    if (!Guid.TryParseExact(node.first, "N", out var a) ||
                        !Guid.TryParseExact(node.second, "N", out var b) || a == b ||
                        !people.TryGetValue(a, out first) || !people.TryGetValue(b, out second))
                        throw new InvalidDataException("Invalid parent links.");
                    roots.Remove(a);
                    roots.Remove(b);
                }
                last = new Lineage(id, first, second);
                people.Add(id, last);
                roots.Add(id);
            }
            if (roots.Count != 1)
                throw new InvalidDataException("Unrelated entries in lineage.");
            return last;
        }
    }
}
