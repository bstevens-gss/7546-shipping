namespace CpsMrp
{
    public sealed class CpsLine
    {
        public string OrderNo { get; set; }
        public string OrderLineRaw { get; set; }
        public int OrderLineNumber { get; set; }
        public string OrderSuffix { get; set; }
        public string Part { get; set; }
        public string Location { get; set; }
        public double QtyBo { get; set; }
        public int Picked { get; set; }
        public int DisplayFlag { get; set; }
    }

    public sealed class CpsBin
    {
        public string Part { get; set; }
        public string Location { get; set; }
        public string Lot { get; set; }
        public string Bin { get; set; }
        public string Heat { get; set; }
        public string Serial { get; set; }
        public double Quantity { get; set; }
        public bool Allocated { get; set; }
        public string AllocType { get; set; }
    }

    public sealed class CpsItemRow
    {
        public string OrderNo { get; set; }
        public string OrderLineRaw { get; set; }
        public string OrderSuffix { get; set; }
        public string Part { get; set; }
        public string Location { get; set; }
        public string Lot { get; set; }
        public string Bin { get; set; }
        public string Heat { get; set; }
        public string Serial { get; set; }
        public double Quantity { get; set; }
    }
}
