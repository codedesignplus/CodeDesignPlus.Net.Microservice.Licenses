using System;
using CodeDesignPlus.Net.ValueObjects.User;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// Who buys a license: the person who pays and becomes the administrator of the residential complex.
/// </summary>
public class BuyerDto
{
    /// <summary>
    /// The full name of the buyer.
    /// </summary>
    /// <example>María Fernanda Gómez Restrepo</example>
    public string Name { get; set; } = null!;
    /// <summary>
    /// The mobile phone of the buyer, in international format.
    /// </summary>
    /// <example>+573104567890</example>
    public string Phone { get; set; } = null!;
    /// <summary>
    /// The email of the buyer: the purchase receipt and the access to the platform go there.
    /// </summary>
    /// <example>administracion@losalmendros.com.co</example>
    public string Email { get; set; } = null!;
    /// <summary>
    /// The type of identity document of the buyer.
    /// </summary>
    public TypeDocument TypeDocument { get; set; } = null!;
    /// <summary>
    /// The number of the identity document of the buyer.
    /// </summary>
    /// <example>52814736</example>
    public string Document { get; set; } = null!;
    /// <summary>
    /// The address of the buyer.
    /// </summary>
    public Net.ValueObjects.User.Address ShippingAddress { get; set; } = null!;
}
