namespace WarehouseApp.Models
{
    public class Product
    {
        public string Article { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public int SupplierId { get; set; }
    }
}