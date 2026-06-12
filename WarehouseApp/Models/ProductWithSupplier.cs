namespace WarehouseApp.Models
{
    public class ProductWithSupplier
    {
        public string Article { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public string SupplierName { get; set; }
        public int SupplierId { get; set; }
    }
}