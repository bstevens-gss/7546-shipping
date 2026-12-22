using System.Linq;
using CpsMrp;
using Xunit;

namespace CpsMrp.Tests
{
    public class CpsEngineTests
    {
        [Fact]
        public void AllocatedLine_ShowsOnlyThatOrdersLots()
        {
            var line = ReadyLine("3168", "0010", "0000", "PLATE", "01", 4);
            var bins = new[]
            {
                Bin("PLATE", "01", "0003168-001", "A1", "", "", 4, "S"),
                Bin("PLATE", "01", "MILL-B", "B2", "", "", 100, ""),
                Bin("PLATE", "01", "0009999-001", "C3", "", "", 7, "S")
            };

            var rows = CpsEngine.RowsForLine(line, bins, "LOT");

            Assert.Equal(new[] { "A1" }, rows.Select(x => x.Bin).ToArray());
            Assert.Equal(4, rows[0].Quantity);
        }

        [Fact]
        public void UnallocatedLine_ShowsEveryOnHandRowPastOpenQuantity()
        {
            var line = ReadyLine("3168", "0020", "0000", "PLATE", "01", 4);
            var bins = new[]
            {
                Bin("PLATE", "01", "MILL-A", "O1", "", "", 5, ""),
                Bin("PLATE", "01", "MILL-B", "E1", "", "", 5, ""),
                Bin("PLATE", "01", "MILL-C", "Z9", "", "", 5, "")
            };

            var rows = CpsEngine.BuildRows(new[] { line }, bins, "LOT");

            Assert.Equal(3, rows.Count);
            Assert.Equal(15, rows.Sum(x => x.Quantity));
            Assert.Equal(new[] { "E1", "O1", "Z9" }, rows.Select(x => x.Bin).ToArray());
        }

        [Fact]
        public void UnallocatedLine_LeavesOffStockAllocatedToAnotherOrder()
        {
            var line = ReadyLine("3168", "0020", "0000", "PLATE", "01", 4);
            var bins = new[]
            {
                Bin("PLATE", "01", "MILL-A", "O1", "", "", 5, ""),
                Bin("PLATE", "01", "MILL-B", "E1", "", "", 5, ""),
                Bin("PLATE", "01", "0009999-001", "C3", "", "", 7, "S"),
                Bin("PLATE", "01", "WO", "W1", "", "", 3, "W"),
                Bin("PLATE", "01", "STAGE", "T1", "", "", 2, "T"),
                Bin("PLATE", "01", "PO", "P1", "", "", 2, "P"),
                Bin("PLATE", "01", "CUST", "C1", "", "", 2, "C"),
                Bin("PLATE", "01", "USER", "U1", "", "", 2, "U"),
                Bin("PLATE", "01", "CONSIGN", "G1", "", "", 2, "G"),
                Bin("PLATE", "01", "FLAG", "Y1", "", "", 2, "", true)
            };

            var rows = CpsEngine.RowsForLine(line, bins, "LOT");

            Assert.Equal(new[] { "E1", "O1" }, rows.Select(x => x.Bin).ToArray());
            Assert.Equal(10, rows.Sum(x => x.Quantity));
        }

        [Fact]
        public void PartialAllocation_DoesNotListFreeStock()
        {
            var line = ReadyLine("3168", "0010", "0000", "PLATE", "01", 10);
            var bins = new[]
            {
                Bin("PLATE", "01", "0003168-001", "A1", "H1", "S1", 6, "S"),
                Bin("PLATE", "01", "FREE", "B2", "", "", 50, "")
            };

            var rows = CpsEngine.RowsForLine(line, bins, "LOT");

            Assert.Single(rows);
            Assert.Equal("A1", rows[0].Bin);
        }

        [Fact]
        public void PickedLine_IsClearedAndNotRewritten()
        {
            var picked = ReadyLine("3168", "0010", "0000", "PLATE", "01", 4);
            picked.Picked = 1;
            var bins = new[] { Bin("PLATE", "01", "MILL-A", "A1", "", "", 4, "") };

            Assert.True(CpsEngine.TouchesLine(picked));
            Assert.True(CpsEngine.IsPicked(picked));
            Assert.Empty(CpsEngine.BuildRows(new[] { picked }, bins, "LOT"));
        }

        [Fact]
        public void NotReadyLine_IsLeftAlone()
        {
            var line = ReadyLine("3168", "0010", "0000", "PLATE", "01", 4);
            line.DisplayFlag = 0;
            var bins = new[] { Bin("PLATE", "01", "MILL-A", "A1", "", "", 4, "") };

            Assert.False(CpsEngine.TouchesLine(line));
            Assert.Empty(CpsEngine.BuildRows(new[] { line }, bins, "LOT"));
        }

        [Fact]
        public void HeatOption_MatchesTheHeatField()
        {
            var line = ReadyLine("188", "0010", "0001", "BEAM", "02", 2);
            var bins = new[]
            {
                Bin("BEAM", "02", "LOT1", "A1", "0000188-001", "SER", 2, "S"),
                Bin("BEAM", "02", "0000188-001", "B2", "HEAT2", "", 9, "S")
            };

            var rows = CpsEngine.RowsForLine(line, bins, CpsEngine.FieldForOption(2));

            Assert.Equal(new[] { "A1" }, rows.Select(x => x.Bin).ToArray());
        }

        private static CpsLine ReadyLine(string orderNo, string line, string suffix, string part, string location, double qtyBo)
        {
            return new CpsLine
            {
                OrderNo = orderNo,
                OrderLineRaw = line,
                OrderLineNumber = CpsEngine.LineNumber(line),
                OrderSuffix = suffix,
                Part = part,
                Location = location,
                QtyBo = qtyBo,
                Picked = 0,
                DisplayFlag = 1
            };
        }

        private static CpsBin Bin(string part, string location, string lot, string bin, string heat, string serial, double qty, string allocType, bool? allocated = null)
        {
            return new CpsBin
            {
                Part = part,
                Location = location,
                Lot = lot,
                Bin = bin,
                Heat = heat,
                Serial = serial,
                Quantity = qty,
                Allocated = allocated ?? allocType == "S",
                AllocType = allocType
            };
        }
    }
}
