using System;
using System.ComponentModel.DataAnnotations;

namespace Tablo.Domain.Entities;

public sealed class PlatformBusinessRecord
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    [MaxLength(20)] public string Kind { get; set; } = "";
    [MaxLength(160)] public string Title { get; set; } = "";
    [MaxLength(160)] public string? Assignee { get; set; }
    [MaxLength(20)] public string? Priority { get; set; }
    [MaxLength(4000)] public string? Notes { get; set; }
    [MaxLength(120)] public string? Reference { get; set; }
    public DateOnly Date { get; set; }
    public DateOnly? RenewalDate { get; set; }
    public decimal? Amount { get; set; }
    public Guid? LinkedCaseId { get; set; }
    public Guid? ExceptionLogId { get; set; }
    public bool Closed { get; set; }
}
