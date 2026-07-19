namespace System_For_Phone.Models.ViewModels.Dashboard
{
    public class DashboardViewModel
    {
        public decimal TodayRevenue { get; set; }
        public decimal TodayProfit { get; set; }
        public decimal MonthRevenue { get; set; }
        public decimal MonthProfit { get; set; }
        public decimal InventoryValue { get; set; }
        public int TotalSales { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int CustomerCount { get; set; }
        public int NewCustomersThisMonth { get; set; }
        public decimal TotalCustomerDebts { get; set; }
        public decimal TotalSupplierDebts { get; set; }
        public int OverdueDebtsCount { get; set; }
        public decimal TodayDeviceSales { get; set; }
        public decimal TodayAccessorySales { get; set; }
        public int StagnantProductsCount { get; set; }
        public int ActiveRepairJobsCount { get; set; }
    }
}
