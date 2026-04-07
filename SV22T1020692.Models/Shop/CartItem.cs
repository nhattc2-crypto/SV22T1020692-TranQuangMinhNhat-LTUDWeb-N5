using SV22T1020692.Shop.Models;
public class CartItem
{
    public int ProductID { get; set; } 
    public required string ProductName { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
