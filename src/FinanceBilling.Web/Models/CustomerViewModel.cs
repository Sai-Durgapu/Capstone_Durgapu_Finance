namespace FinanceBilling.Web.Models;

public class CustomerViewModel
{
    public int Id { get; set; }

    public string CustomerCode { get; set; } = "";

    public string Name { get; set; } = "";

    public string Email { get; set; } = "";

    public string Phone { get; set; } = "";

    public string Address { get; set; } = "";

    public string Type { get; set; } = "Individual";
}