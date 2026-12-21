using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SporeSlop.Genetics
{
    // One playable creature. Finished lines stay on this device and contain no genes.
    public sealed class CreatureProfile
    {
        [Serializable]
        sealed class FinishedLine
        {
            public CreatureSnapshot.Node[] family;
        }

        [Serializable]
        sealed class Save
        {
            public int version;
            public CreatureSnapshot active;
            public FinishedLine[] history;
        }

        readonly List<Lineage> _history = new();
        public CreatureRecord Active { get; private set; }
        public IReadOnlyList<Lineage> History => _history;

        public void Confirm(CreatureRecord body)
        {
            if (Active != null && Active.Family.Id == body.Family.Id && Active.ModelId != body.ModelId)
                throw new InvalidDataException("A living creature cannot switch models.");
            if (Active != null && Active.Family.Id != body.Family.Id)
            {
                if (body.Family.First == null)
                    _history.Add(Active.Family);
                else if (body.Family.First.Id != Active.Family.Id)
                    throw new InvalidDataException("This child belongs to another parent.");
            }
            Active = body;
        }

        public string Encode(DiploidGenome rules)
        {
            var history = new FinishedLine[_history.Count];
            for (int i = 0; i < history.Length; i++)
                history[i] = new FinishedLine { family = CreatureSnapshot.Flatten(_history[i]) };
            return JsonUtility.ToJson(new Save
            {
                version = 5, active = CreatureSnapshot.Capture(Active, rules), history = history
            });
        }

        public static CreatureProfile Decode(string json, DiploidGenome rules)
        {
            var file = JsonUtility.FromJson<Save>(json);
            if (file != null && file.version > 5)
                throw new NotSupportedException("Unsupported profile version.");
            if (file == null || file.version is not (1 or 2 or 3 or 4 or 5) || file.active == null || file.history == null)
                throw new InvalidDataException("Missing profile data.");
            var profile = new CreatureProfile { Active = file.active.Restore(rules) };
            foreach (var line in file.history)
                profile._history.Add(CreatureSnapshot.Rebuild(line?.family));
            return profile;
        }
    }
}
