using System;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;

/// <summary>
/// A module of the platform included in a license: a functional area such as common areas or parking.
/// </summary>
public class ModuleDto : IDtoBase
{
    /// <summary>
    /// The identifier of the module.
    /// </summary>
    /// <example>5d2f8a90-1c3e-4b7a-8e6f-0a9b2c4d6e81</example>
    public Guid Id { get; set; }
    /// <summary>
    /// The name of the module.
    /// </summary>
    /// <example>Zonas comunes</example>
    public required string Name { get; set; }
    /// <summary>
    /// What the module does.
    /// </summary>
    /// <example>Bookings of the gym, the party room and the barbecue area, with their rules and fees.</example>
    public required string Description { get; set; }
}
