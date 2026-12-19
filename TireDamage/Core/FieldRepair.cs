using System;
using System.Collections.Generic;

namespace TireDamage
{
    internal enum RepairKind
    {
        None = 0,
        Patch = 1,
        Spare = 2,
    }

    /// <summary>What a field repair would do: which tire and how, or why nothing can be done.</summary>
    internal sealed class RepairPlan
    {
        public RepairPlan(int tire, RepairKind kind, string reason)
        {
            Tire = tire;
            Kind = kind;
            Reason = reason;
        }

        public int Tire { get; }
        public RepairKind Kind { get; }

        /// <summary>Why nothing can be repaired (Kind == None), else null.</summary>
        public string Reason { get; }
    }

    /// <summary>
    /// Field repairs: the tool kit (reusable) patches a popped tire; a spare wheel (one use each until
    /// the next service) replaces a ruptured one, or a popped one when there's no tool kit.
    /// </summary>
    internal static class FieldRepair
    {
        /// <summary>
        /// Repair for one chosen tire (menu): popped → tool kit patch, else a spare; ruptured → a spare.
        /// </summary>
        public static RepairPlan PlanFor(IReadOnlyList<Tire> tires, int index, bool hasToolKit, int sparesLeft)
        {
            if (tires == null || index < 0 || index >= tires.Count) return new RepairPlan(-1, RepairKind.None, "No such tire.");
            switch (tires[index].State)
            {
                case TireState.Popped:
                    if (hasToolKit) return new RepairPlan(index, RepairKind.Patch, null);
                    return sparesLeft > 0
                        ? new RepairPlan(index, RepairKind.Spare, null)
                        : new RepairPlan(-1, RepairKind.None, "needs a tool kit or a spare");
                case TireState.Ruptured:
                    return sparesLeft > 0
                        ? new RepairPlan(index, RepairKind.Spare, null)
                        : new RepairPlan(-1, RepairKind.None, "needs a spare wheel");
                default:
                    return new RepairPlan(-1, RepairKind.None, "OK");
            }
        }

        /// <summary>Counts parts whose name contains any keyword and no excluded word (case-insensitive).</summary>
        public static int CountParts(IEnumerable<string> partNames, IReadOnlyList<string> keywords, IReadOnlyList<string> exclude)
        {
            int n = 0;
            if (partNames == null || keywords == null || keywords.Count == 0) return 0;
            foreach (var name in partNames)
            {
                if (string.IsNullOrEmpty(name)) continue;
                if (!ContainsAny(name, keywords)) continue;
                if (exclude != null && ContainsAny(name, exclude)) continue;
                n++;
            }
            return n;
        }

        private static bool ContainsAny(string name, IReadOnlyList<string> words)
        {
            foreach (var w in words)
                if (name.Contains(w, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Comma-separated keywords → trimmed, non-empty list.</summary>
        /// <summary>Default spare-wheel keywords before 0.8.2 (RoofSpare, the roof-mounted spare, was missed).</summary>
        public const string OldSpareKeywords = "sparewheel";

        /// <summary>Default spare-wheel keywords.</summary>
        public const string SpareKeywords = "sparewheel,roofspare";

        /// <summary>
        /// The keywords to store instead of a saved value, or null to keep it: a value that is still
        /// the old default (any case or spacing) becomes the new default; a custom list is kept.
        /// </summary>
        public static string UpgradeSpareKeywords(string saved)
        {
            var words = ParseKeywords(saved);
            return words.Count == 1 && string.Equals(words[0], OldSpareKeywords, StringComparison.OrdinalIgnoreCase)
                ? SpareKeywords : null;
        }

        public static List<string> ParseKeywords(string csv)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(csv)) return list;
            foreach (var part in csv.Split(','))
            {
                var t = part.Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list;
        }

        /// <summary>
        /// "FL"/"FR"/"RL"/"RR" from a wheel's position in the car's local space (x right, z forward),
        /// with a middle axle ("ML"/"MR") when the car has more than two axles' worth of spread.
        /// </summary>
        public static string WheelLabel(float localX, float localZ, float minZ, float maxZ)
        {
            string side = localX < 0f ? "L" : "R";
            float span = maxZ - minZ;
            if (!(span > 0.01f)) return "F" + side;
            float t = (localZ - minZ) / span;
            string axle = t >= 0.67f ? "F" : t <= 0.33f ? "R" : "M";
            return axle + side;
        }

        public static string Describe(TireState state, float health) => state switch
        {
            TireState.Popped => "POPPED",
            TireState.Ruptured => "RUPTURED",
            _ => $"{Math.Round(health * 100f)}%",
        };
    }
}
