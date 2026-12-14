using System;
using System.Collections.Generic;
using NUnit.Framework;
using SporeSlop.Genetics;
using UnityEditor;
using UnityEngine;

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
