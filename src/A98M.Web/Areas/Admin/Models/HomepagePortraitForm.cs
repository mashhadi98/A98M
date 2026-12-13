using System.ComponentModel.DataAnnotations;
using A98M.Application.Portfolio;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace A98M.Web.Areas.Admin.Models;

public sealed class HomepagePortraitForm
{
    [BindNever]
    public string Culture { get; set; } = "";

    public Guid EditToken { get; set; }
    public Guid? PortraitId { get; set; }
    public string? Version { get; set; }

    [StringLength(250)]
    public string? Alt { get; set; }

    [StringLength(500)]
    public string? Caption { get; set; }

    [BindNever]
    public ProjectImage? Preview { get; set; }
}
