using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CpsMrp
{
    public sealed class Runner
    {
        public string Execute(string workDirectory)
        {
            if (string.IsNullOrWhiteSpace(workDirectory))
            {
                return "ERR missing work directory";
            }
            try
            {
                var field = ReadAllocatedField(Path.Combine(workDirectory, "CpsMrp_options.csv"));
                var lines = ReadLines(Path.Combine(workDirectory, "CpsMrp_lines.csv"));
                var bins = ReadBins(Path.Combine(workDirectory, "CpsMrp_items.csv"));
                var rows = CpsEngine.BuildRows(lines, bins, field);
                WriteItems(Path.Combine(workDirectory, "CpsMrp_itembins.csv"), rows);
                return rows.Count > 0 ? "WRITE" : "CLEAR";
            }
            catch (Exception ex)
            {
                return "ERR " + ex.Message;
            }
        }

        public static string ReadAllocatedField(string path)
        {
            var row = Csv.Read(path).FirstOrDefault(x => CpsEngine.ParseInt(Cell(x, "ID")) == 401187);
            if (row == null)
            {
                return string.Empty;
            }
            return CpsEngine.FieldForOption(CpsEngine.ParseInt(Cell(row, "F_LONG")));
        }

        public static List<CpsLine> ReadLines(string path)
        {
            return Csv.Read(path).Select(row =>
            {
                var rawLine = Cell(row, "ORDER_LINE");
                return new CpsLine
                {
                    OrderNo = Cell(row, "ORDER_NO").Trim(),
                    OrderLineRaw = rawLine.Trim(),
                    OrderLineNumber = CpsEngine.LineNumber(rawLine),
                    OrderSuffix = Cell(row, "ORDER_SUFFIX").Trim(),
                    Part = Cell(row, "PART").Trim(),
                    Location = Cell(row, "LOCATION").Trim(),
                    QtyBo = ParseDouble(Cell(row, "QTY_BO")),
                    Picked = FlagValue(Cell(row, "PICKED")),
                    DisplayFlag = FlagValue(Cell(row, "PCKLST_DISP_FLAG"))
                };
            }).ToList();
        }

        public static List<CpsBin> ReadBins(string path)
        {
            return Csv.Read(path).Select(row => new CpsBin
            {
                Part = Cell(row, "PART").Trim(),
                Location = Cell(row, "LOCATION").Trim(),
                Lot = Cell(row, "LOT").Trim(),
                Bin = Cell(row, "BIN").Trim(),
                Heat = Cell(row, "HEAT").Trim(),
                Serial = Cell(row, "SERIAL_NUMBER").Trim(),
                Quantity = ParseDouble(Cell(row, "QUANTITY")),
                Allocated = FlagValue(Cell(row, "ALLOCATED")) == 1,
                AllocType = Cell(row, "ALLOC_TYPE").Trim()
            }).ToList();
        }

        private static void WriteItems(string path, IReadOnlyList<CpsItemRow> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine("ORDER_NO,ORDER_LINE,ORDER_SUFFIX,PART,LOC,LOT,BIN,HEAT,SERIAL_NUMBER,QUANTITY,MODIFIED_BY_PROG,MODIFIED_BY_USER,MODIFIED_BY_DATE");
            var today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            foreach (var row in rows)
            {
                sb.Append(Csv.Escape(row.OrderNo)).Append(',')
                    .Append(Csv.Escape(row.OrderLineRaw)).Append(',')
                    .Append(Csv.Escape(row.OrderSuffix)).Append(',')
                    .Append(Csv.Escape(row.Part)).Append(',')
                    .Append(Csv.Escape(row.Location)).Append(',')
                    .Append(Csv.Escape(row.Lot)).Append(',')
                    .Append(Csv.Escape(row.Bin)).Append(',')
                    .Append(Csv.Escape(row.Heat)).Append(',')
                    .Append(Csv.Escape(row.Serial)).Append(',')
                    .Append(row.Quantity.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append("CPSMRP,,")
                    .Append(today)
                    .AppendLine();
            }
            File.WriteAllText(path, sb.ToString());
        }

        private static string Cell(Dictionary<string, string> row, string name)
        {
            string value;
            return row.TryGetValue(name, out value) ? value ?? string.Empty : string.Empty;
        }

        private static double ParseDouble(string value)
        {
            double parsed;
            if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return double.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out parsed) ? parsed : 0;
        }

        private static int FlagValue(string value)
        {
            var raw = (value ?? string.Empty).Trim();
            if (raw == "1" || raw == "-1")
            {
                return 1;
            }
            if (raw.Equals("true", StringComparison.OrdinalIgnoreCase) || raw.Equals("Y", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }
            return 0;
        }
    }

    internal static class Csv
    {
        public static List<Dictionary<string, string>> Read(string path)
        {
            var rows = new List<Dictionary<string, string>>();
            if (!File.Exists(path))
            {
                return rows;
            }
            var lines = Parse(File.ReadAllText(path));
            if (lines.Count == 0)
            {
                return rows;
            }
            var header = lines[0];
            for (var i = 1; i < lines.Count; i++)
            {
                if (lines[i].Count == 1 && string.IsNullOrWhiteSpace(lines[i][0]))
                {
                    continue;
                }
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var c = 0; c < header.Count && c < lines[i].Count; c++)
                {
                    map[header[c].Trim()] = lines[i][c];
                }
                rows.Add(map);
            }
            return rows;
        }

        public static string Escape(string value)
        {
            var text = value ?? string.Empty;
            if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            }
            return text;
        }

        private static List<List<string>> Parse(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            var quoted = false;
            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                if (quoted)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        cell.Append(ch);
                    }
                    continue;
                }
                if (ch == '"')
                {
                    quoted = true;
                }
                else if (ch == ',')
                {
                    row.Add(cell.ToString());
                    cell.Clear();
                }
                else if (ch == '\n')
                {
                    row.Add(cell.ToString().TrimEnd('\r'));
                    cell.Clear();
                    rows.Add(row);
                    row = new List<string>();
                }
                else if (ch != '\r')
                {
                    cell.Append(ch);
                }
            }
            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                rows.Add(row);
            }
            return rows;
        }
    }
}
