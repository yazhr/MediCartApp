namespace MediCartApp.Entity
{
    // Interface defining the contract for any item that can be added to a shopping cart.
    // Satisfies the OOP requirement to use at least one interface.
    public interface ICartItem
    {
        string AddToCart();
    }
}