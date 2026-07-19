namespace System_For_Phone.Models.ViewModels.Inventory
{
    public class StockCountItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int SystemQuantity { get; set; }
        public int ActualQuantity { get; set; }
        public string? Notes { get; set; }
    }
}
