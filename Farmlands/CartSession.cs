using Farmlands.Domain.Model;

namespace Farmlands;

/// <summary>Keeps the cart in the visitor's server-side session as compact JSON, so the browser holds only a session cookie.</summary>
public static class CartSession
{
    private const string Key = "cart";

    public static Cart Load(ISession session) => Cart.FromJson(session.GetString(Key));

    public static void Save(ISession session, Cart cart)
    {
        if (cart.IsEmpty)
        {
            session.Remove(Key);
        }
        else
        {
            session.SetString(Key, cart.ToJson());
        }
    }
}
