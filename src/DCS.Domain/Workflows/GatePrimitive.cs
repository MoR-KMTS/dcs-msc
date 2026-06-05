namespace DCS.Domain.Workflows;

/// <summary>
/// The four MSC gate decision primitives (from ddd/MSC/annexes/gates.///yaml).
/// </summary>
public enum GatePrimitive
{
    Sequential,
    Conditional,
    NofN,
    Sla,
}