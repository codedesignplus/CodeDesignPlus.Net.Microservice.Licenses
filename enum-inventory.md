# Inventario de enums

Una fila por cada `public enum` de este repositorio. El CI falla si un enum del código no tiene fila, o si una fila ya no
corresponde a ningún enum (`enum-inventory-guardrails.py`, en `codedesignplus/workflows`).

Antes de añadir una fila, el enum pasa tres pruebas. Si cumple una sola, no es un enum: es un catálogo, y se siembra.

1. Nada se bifurca sobre él.
2. La lista no es nuestra: la decide la ley, un país o un estándar.
3. Alguien de fuera del equipo podría necesitar añadir un valor.

Si sobrevive a las tres, la justificación nombra **la bifurcación concreta** que habría que escribir para añadir un valor.
Las filas `sin clasificar` son anteriores a esta regla y se revisan al trabajar en su módulo; una fila nueva no nace así.

| Enum | Solución | Clasificación | Justificación |
|---|---|---|---|
| AttributeCombination | CodeDesignPlus.Net.Microservice.Licenses | enum | `AttributeCombiner.Merge` bifurca: Sum suma enteros, Max toma el mayor, Or hace «o» de sí/no; `PackageAttribute.HasValidValue` exige entero o sí/no según el valor y ms-tenants tiene la misma regla en `EffectiveAttributes`. Viaja como texto en `PackageTenant`; una regla nueva pide su caso en los dos micros (pendings/739) |
| BillingModel | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| BillingType | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| CreditMovementKind | CodeDesignPlus.Net.Microservice.Licenses | enum | `CreditMovement.IsDebit` decide si el movimiento suma o resta del saldo a favor (solo AppliedToOrder resta) y `SubscriptionSettlement`/`SubscriptionCheckout` eligen el motivo según el desenlace del pago; el motivo entra en el id derivado del movimiento (pendings/738) |
| ElectronicDocumentState | CodeDesignPlus.Net.Microservice.Licenses | enum | máquina de estado del documento electrónico de una orden: `IssueOrderInvoiceCommandHandler` envía solo los Requested y deja NeedsReview sin enviar, el repositorio no deja que un rechazo tardío pise un Validated y la nota sobre una factura Requested espera; un estado nuevo pide su rama ahí (pendings/661) |
| ExpirationStage | CodeDesignPlus.Net.Microservice.Licenses | enum | `ExpirationNotices.Due` decide la etapa por los días que faltan (antes, el día del vencimiento, al terminar la gracia) y el consumidor de Kappali elige plantilla, texto y tipo de aviso por etapa; viaja como texto en el evento (pendings/736) |
| NextActionType | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| OrderType | CodeDesignPlus.Net.Microservice.Licenses | enum | `OrderAggregate.SetPaymentStatus` bifurca: Purchase aprovisiona la copropiedad, Renewal y Change publican su evento, Package fija el periodo del paquete con `PackageTerm` y publica `SubscriptionPackagesPurchased`; `SubscriptionSettlement` inactiva lo acreditado de la licencia en Change; `SubscriptionTimeline` excluye Package de la licencia (pendings/735, 738, 739) |
| PackageComponentKind | CodeDesignPlus.Net.Microservice.Licenses | enum | `PackagePricing.Quote` bifurca: Quantity cobra unidades por precio unitario, Tiered el precio del tramo, Toggle el precio si está encendido y Volume las unidades entregadas (lo elegido por su multiplicador) al precio del tramo de volumen en que cae lo elegido; `PackageRules.EnsureComponents` valida rango, tramos, sí/no o tramos de volumen según el tipo (pendings/739 y 744) |
| PackageKind | CodeDesignPlus.Net.Microservice.Licenses | enum | `PackagePricing.Quote` y `PackageRules.EnsureContent` bifurcan: Fixed cobra su precio y aporta sus atributos, Configurable suma sus componentes con base y mínimo (pendings/739) |
| PaymentFailureReason | CodeDesignPlus.Net.Microservice.Licenses | enum | gemelo del de ms-payments, que lo publica como número en `PaymentResponseAssociatedDomainEvent`: `OrderAggregate` lo guarda en la orden y fija `Expired` cuando el pago vence sin motivo (`None`), y la renovación y el cambio de licencia (`useLicensePayment`) eligen el texto del rechazo por valor; `None = 0` es «sin motivo», no un motivo; un motivo nuevo exige su texto ahí (pendings/622, 738) |
| PaymentStatus | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| ProvisioningStatus | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| ProvisioningStepStatus | CodeDesignPlus.Net.Microservice.Licenses | sin clasificar | — |
| SubscriptionStatus | CodeDesignPlus.Net.Microservice.Licenses | enum | `SubscriptionTimeline.StatusAt` lo calcula con la ventana de avisos y los días de gracia; la pantalla de la organización elige insignia y acciones por valor (pendings/735, 737) |
| TaxTreatment | CodeDesignPlus.Net.Microservice.Licenses | enum | `Price.Create` bifurca: Taxed exige tarifa mayor que cero y ninguna base legal, Excluded y Exempt tarifa cero y base legal; el recibo (`ReceiptEmailVariables.TaxLabel`) elige la fila del impuesto y la factura (661) marca distinto el excluido y el exento. Es la forma del cálculo, no la lista de normas, que va como texto en `TaxLegalBasis`; un tratamiento nuevo pide su regla en `Price` (pendings/662) |
