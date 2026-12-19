using System.Collections.Generic;

namespace TireDamage.Tests
{
    public class FieldRepairTests
    {
        private static readonly string[] SparesWords = { "sparewheel" };
        private static readonly string[] Wreath = { "wreath" };
        private static readonly string[] ToolWords = { "pipewrench", "hiliftjack" };
        private static readonly string[] MountedParts =
        {
            "AirHorns", "Sparewheel_Rear", "Sparewheel_Wreath", "Sparewheel_cover_00",
            "Side_Tool_Sledgehammer", "Side_Tool_PipeWrench", "", null,
        };
        private static readonly string[] Keywords = { "jerry", "fuel", "tank" };

        private static List<Tire> Tires(params TireState[] states)
        {
            var list = new List<Tire>();
            foreach (var s in states)
            {
                var t = new Tire();
                t.Force(s, 1f);
                list.Add(t);
            }
            return list;
        }

        [Fact]
        public void PlanFor_PoppedWithToolKit_Patches()
        {
            var plan = FieldRepair.PlanFor(Tires(TireState.Ok, TireState.Popped), 1, true, 1);

            Assert.Equal(RepairKind.Patch, plan.Kind);
            Assert.Equal(1, plan.Tire);
        }

        [Fact]
        public void PlanFor_PoppedWithoutToolKit_FitsSpare()
        {
            Assert.Equal(RepairKind.Spare, FieldRepair.PlanFor(Tires(TireState.Popped), 0, false, 1).Kind);
        }

        [Fact]
        public void PlanFor_PoppedNothingAvailable_Explains()
        {
            var plan = FieldRepair.PlanFor(Tires(TireState.Popped), 0, false, 0);

            Assert.Equal(RepairKind.None, plan.Kind);
            Assert.Contains("tool kit", plan.Reason);
        }

        [Fact]
        public void PlanFor_RupturedWithSpare_FitsSpareEvenWithToolKit()
        {
            Assert.Equal(RepairKind.Spare, FieldRepair.PlanFor(Tires(TireState.Ruptured), 0, true, 1).Kind);
        }

        [Fact]
        public void PlanFor_RupturedNoSpare_Explains()
        {
            var plan = FieldRepair.PlanFor(Tires(TireState.Ruptured), 0, true, 0);

            Assert.Equal(RepairKind.None, plan.Kind);
            Assert.Contains("spare", plan.Reason);
        }

        [Fact]
        public void PlanFor_HealthyTire_Nothing()
        {
            Assert.Equal(RepairKind.None, FieldRepair.PlanFor(Tires(TireState.Ok), 0, true, 1).Kind);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(2)]
        public void PlanFor_BadIndex_Nothing(int index)
        {
            Assert.Equal(RepairKind.None, FieldRepair.PlanFor(Tires(TireState.Popped, TireState.Popped), index, true, 1).Kind);
            Assert.Equal(RepairKind.None, FieldRepair.PlanFor(null, 0, true, 1).Kind);
        }

        [Fact]
        public void CountParts_SparesExcludingDecorations()
        {
            Assert.Equal(2, FieldRepair.CountParts(MountedParts, SparesWords, Wreath));
        }

        [Fact]
        public void CountParts_ToolKit_CaseInsensitive()
        {
            Assert.Equal(1, FieldRepair.CountParts(MountedParts, ToolWords, null));
        }

        [Fact]
        public void CountParts_NoKeywordsOrParts_Zero()
        {
            Assert.Equal(0, FieldRepair.CountParts(MountedParts, new List<string>(), null));
            Assert.Equal(0, FieldRepair.CountParts(MountedParts, null, null));
            Assert.Equal(0, FieldRepair.CountParts(null, SparesWords, null));
        }

        [Fact]
        public void ParseKeywords_TrimsAndDropsEmpty()
        {
            Assert.Equal(Keywords, FieldRepair.ParseKeywords(" jerry, ,fuel ,tank,"));
            Assert.Empty(FieldRepair.ParseKeywords("  "));
            Assert.Empty(FieldRepair.ParseKeywords(null));
        }

        [Theory]
        [InlineData(-0.8f, 1.4f, "FL")]
        [InlineData(0.8f, 1.4f, "FR")]
        [InlineData(-0.8f, -1.4f, "RL")]
        [InlineData(0.8f, -1.4f, "RR")]
        [InlineData(-0.8f, 0f, "ML")]
        [InlineData(0f, 0f, "MR")]
        public void WheelLabel_Position_ReturnsCorner(float x, float z, string expected)
        {
            Assert.Equal(expected, FieldRepair.WheelLabel(x, z, -1.4f, 1.4f));
        }

        [Theory]
        [InlineData(-1f, "FL")]
        [InlineData(1f, "FR")]
        public void WheelLabel_NoSpread_TreatedAsFront(float x, string expected)
        {
            Assert.Equal(expected, FieldRepair.WheelLabel(x, 0f, 0f, 0f));
            Assert.Equal(expected, FieldRepair.WheelLabel(x, 0f, float.NaN, float.NaN));
        }

        [Theory]
        [InlineData((int)TireState.Ok, 0.724f, "72%")]
        [InlineData((int)TireState.Popped, 0f, "POPPED")]
        [InlineData((int)TireState.Ruptured, 0f, "RUPTURED")]
        public void Describe_State_Text(int state, float health, string expected)
        {
            Assert.Equal(expected, FieldRepair.Describe((TireState)state, health));
        }

        [Theory]
        [InlineData("sparewheel")]
        [InlineData(" SpareWheel ")]
        [InlineData("sparewheel,")]
        public void UpgradeSpareKeywords_OldDefault_NewDefault(string saved)
        {
            Assert.Equal(FieldRepair.SpareKeywords, FieldRepair.UpgradeSpareKeywords(saved));
        }

        [Theory]
        [InlineData("sparewheel,roofspare")]
        [InlineData("sparewheel,spare")]
        [InlineData("spare")]
        [InlineData("")]
        [InlineData(null)]
        public void UpgradeSpareKeywords_CustomOrCurrent_Kept(string saved)
        {
            Assert.Null(FieldRepair.UpgradeSpareKeywords(saved));
        }

        [Fact]
        public void CountParts_NewDefault_CountsRoofSpareNotWreath()
        {
            var parts = new[] { "RoofSpare", "Sparewheel_Rear", "Sparewheel_Wreath", "AirHorns" };

            int n = FieldRepair.CountParts(parts, FieldRepair.ParseKeywords(FieldRepair.SpareKeywords), Wreath);

            Assert.Equal(2, n);
        }
    }
}
