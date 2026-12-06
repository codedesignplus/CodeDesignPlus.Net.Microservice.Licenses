using System;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Order.DataTransferObjects;

/// <summary>
/// The license chosen in a purchase and how often it is billed.
/// </summary>
public class LicenseDto
{
    /// <summary>
    /// The identifier of the license in the catalog.
    /// </summary>
    /// <example>7a1c0e52-4b3d-4f6a-9c1e-2d5b8f3a6e01</example>
    public Guid Id { get; set; }

    /// <summary>
    /// How often the license is billed: <c>Monthly</c> or <c>Annually</c>. The license must have a price for it.
    /// </summary>
    /// <example>Annually</example>
    public BillingType BillingType { get; set; }
}
