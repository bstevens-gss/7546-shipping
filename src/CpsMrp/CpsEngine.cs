using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CpsMrp
{
    public static class CpsEngine
    {
        public static string AllocationKey(int salesOrderNumber, int salesOrderLineNumber)
        {
            return salesOrderNumber.ToString("0000000", CultureInfo.InvariantCulture)
                + "-"
                + salesOrderLineNumber.ToString("000", CultureInfo.InvariantCulture);
        }

        public static int LineNumber(string orderLineRaw)
        {
            return ParseInt(orderLineRaw) / 10;
        }

        public static bool IsShipmentSuffix(string orderSuffix)
        {
            var trimmed = (orderSuffix ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }
            for (var i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] < '0' || trimmed[i] > '9')
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsPicked(CpsLine line)
        {
            return line != null && line.Picked == 1;
        }

        public static bool IsReady(CpsLine line)
        {
            return line != null && line.DisplayFlag == 1 && line.Picked != 1;
        }

        public static bool TouchesLine(CpsLine line)
        {
            return line != null && IsShipmentSuffix(line.OrderSuffix) && (IsPicked(line) || IsReady(line));
        }

        public static IReadOnlyList<CpsItemRow> BuildRows(IEnumerable<CpsLine> lines, IEnumerable<CpsBin> bins, string allocatedField)
        {
            var stock = (bins ?? new List<CpsBin>()).Where(bin => bin != null && bin.Quantity > 0).ToList();
            var rows = new List<CpsItemRow>();
            foreach (var line in lines ?? new List<CpsLine>())
            {
                if (!IsReady(line) || !IsShipmentSuffix(line.OrderSuffix))
                {
                    continue;
                }
                foreach (var bin in RowsForLine(line, stock, allocatedField))
                {
                    rows.Add(new CpsItemRow
                    {
                        OrderNo = Trim(line.OrderNo),
                        OrderLineRaw = Trim(line.OrderLineRaw),
                        OrderSuffix = Trim(line.OrderSuffix),
                        Part = Trim(line.Part),
                        Location = Trim(line.Location),
                        Lot = Trim(bin.Lot),
                        Bin = Trim(bin.Bin),
                        Heat = Trim(bin.Heat),
                        Serial = Trim(bin.Serial),
                        Quantity = bin.Quantity
                    });
                }
            }
            return rows;
        }

        public static IReadOnlyList<CpsBin> RowsForLine(CpsLine line, IEnumerable<CpsBin> bins, string allocatedField)
        {
            var part = Trim(line.Part);
            var location = Trim(line.Location);
            var mine = (bins ?? new List<CpsBin>()).Where(bin =>
                bin != null
                && bin.Quantity > 0
                && Same(bin.Part, part)
                && Same(bin.Location, location)).ToList();

            var allocated = mine.Where(bin => IsAllocatedToLine(line, bin, allocatedField)).ToList();
            var chosen = allocated.Count > 0
                ? allocated
                : mine.Where(bin => !IsAllocatedInventory(bin)).ToList();
            return chosen
                .OrderBy(bin => Trim(bin.Bin), StringComparer.OrdinalIgnoreCase)
                .ThenBy(bin => Trim(bin.Lot), StringComparer.OrdinalIgnoreCase)
                .ThenBy(bin => Trim(bin.Heat), StringComparer.OrdinalIgnoreCase)
                .ThenBy(bin => Trim(bin.Serial), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static bool IsAllocatedInventory(CpsBin bin)
        {
            if (bin == null)
            {
                return false;
            }
            if (bin.Allocated)
            {
                return true;
            }
            return Trim(bin.AllocType).Length > 0;
        }

        public static bool IsAllocatedToLine(CpsLine line, CpsBin bin, string allocatedField)
        {
            if (line == null || bin == null)
            {
                return false;
            }
            if (!Same(bin.AllocType, "S"))
            {
                return false;
            }
            var key = AllocationKey(ParseInt(line.OrderNo), line.OrderLineNumber);
            var field = Trim(allocatedField);
            if (field.Length == 0)
            {
                return Same(bin.Lot, key) || Same(bin.Heat, key) || Same(bin.Serial, key);
            }
            if (Same(field, "HEAT"))
            {
                return Same(bin.Heat, key);
            }
            if (Same(field, "SERIAL_NUMBER") || Same(field, "SERIAL"))
            {
                return Same(bin.Serial, key);
            }
            if (Same(field, "LOT"))
            {
                return Same(bin.Lot, key);
            }
            return Same(bin.Lot, key) || Same(bin.Heat, key) || Same(bin.Serial, key);
        }

        public static string FieldForOption(int optionValue)
        {
            if (optionValue == 1)
            {
                return "LOT";
            }
            if (optionValue == 2)
            {
                return "HEAT";
            }
            if (optionValue == 3)
            {
                return "SERIAL_NUMBER";
            }
            return string.Empty;
        }

        public static int ParseInt(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }
            var trimmed = value.Trim();
            int parsed;
            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            var digits = new string(trimmed.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : 0;
        }

        private static bool Same(string left, string right)
        {
            return string.Equals(Trim(left), Trim(right), StringComparison.OrdinalIgnoreCase);
        }

        private static string Trim(string value)
        {
            return (value ?? string.Empty).Trim();
        }
    }
}
