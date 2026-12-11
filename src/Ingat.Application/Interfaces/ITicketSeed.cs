using Ingat.Domain.Entities;

namespace Ingat.Application.Interfaces;

/// <summary>All employee tickets the game can draw from (100+ in the final seed). Read-only during play.</summary>
public interface ITicketSeed
{
    IReadOnlyList<EmployeeTicket> Tickets { get; }
}
