using System.ComponentModel.DataAnnotations;

namespace A98M.Web.Areas.Admin.Models;

public sealed class LoginInput
{
    [Required, StringLength(256)]
    [Display(Name = "Username")]
    public string UserName { get; set; } = "";

    [Required, StringLength(1024)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

