using System.Globalization;
using System.Threading.RateLimiting;
using A98M.Application.Contact;
using A98M.Application.Technical;
using A98M.Web.Contact;
using A98M.Web.Portfolio;
using Microsoft.AspNetCore.Mvc;

namespace A98M.Web.Controllers;

[Route("{culture:siteCulture}/contact")]
public sealed class ContactController(ContactForms forms, ContactCaptcha captcha, ContactSubmission submission,
    HomepageModels home, ICaptchaMedia media, PartitionedRateLimiter<HttpContext> rateLimiter,
    ILogger<ContactController> logger) : Controller
{
    private const string FragmentHeader = "X-Contact-Fragment";
    private bool WantsFragment => Request.Headers[FragmentHeader] == "1";

    [AcceptVerbs("GET", "HEAD")]
    public IActionResult Index([FromRoute] string culture)
    {
        var form = TempData.Remove(ReceiptKey(culture, onHome: false))
            ? forms.Success(HttpContext, culture, onHome: false)
            : forms.Create(HttpContext, culture, onHome: false);
        return View(new ContactPage(form, forms.Links(culture)));
    }

    [HttpPost]
    [RequestSizeLimit(64 * 1024)]
    [RequestFormLimits(ValueCountLimit = 20, ValueLengthLimit = 12 * 1024)]
    public async Task<IActionResult> Send([FromRoute] string culture, [FromForm] ContactPost input,
        [FromForm(Name = "g-recaptcha-response")] string? googleToken, CancellationToken ct)
    {
        var onHome = input.Surface == "home";
        var hasLocal = captcha.GetDisplayCode(HttpContext, culture, input.CaptchaId) is not null;
        using var lease = rateLimiter.AttemptAcquire(HttpContext);
        if (!lease.IsAcquired)
        {
            if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retry.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return await RenderAsync(forms.Create(HttpContext, culture, onHome, input, input.CaptchaId,
                notice: Local(culture, "درخواست‌های زیادی ارسال شد. کمی صبر کنید و دوباره تلاش کنید.",
                    "Too many requests. Wait a moment and try again."),
                issueChallenge: false, submitted: true), StatusCodes.Status429TooManyRequests, ct);
        }

        if (input.Intent == "refresh")
        {
            return await RenderAsync(forms.Create(HttpContext, culture, onHome, input, useLocal: hasLocal,
                submitted: true), StatusCodes.Status200OK, ct);
        }

        ContactSubmissionResult result;
        try
        {
            result = await submission.SubmitAsync(culture, input,
                token => captcha.VerifyAsync(HttpContext, culture, input, googleToken, token), ct);
        }
        catch (ContactStorageException)
        {
            logger.LogError("Contact storage failed for request {TraceId}.", HttpContext.TraceIdentifier);
            return await RenderAsync(forms.Create(HttpContext, culture, onHome, input,
                notice: Local(culture, "ثبت پیام موقتاً ممکن نیست. دوباره تلاش کنید.",
                    "The message could not be saved. Try again shortly."),
                useLocal: hasLocal, submitted: true), StatusCodes.Status503ServiceUnavailable, ct);
        }
        if (result.Captcha == CaptchaVerification.Valid)
        {
            if (WantsFragment)
            {
                var copy = onHome ? (await home.ReadAsync(culture, ct)).ContactCta : null;
                return await RenderAsync(forms.Success(HttpContext, culture, onHome, copy), StatusCodes.Status200OK, ct);
            }

            TempData[ReceiptKey(culture, onHome)] = true;
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Location = onHome ? $"/{culture}#contact" : $"/{culture}/contact";
            return StatusCode(StatusCodes.Status303SeeOther);
        }

        var notice = result.Captcha switch
        {
            CaptchaVerification.Invalid => Local(culture, "تأیید امنیتی انجام نشد. دوباره تلاش کنید.",
                "The security check did not pass. Try again."),
            CaptchaVerification.Unavailable => Local(culture, "سرویس Google در دسترس نیست. کد زیر را وارد کنید.",
                "Google verification is unavailable. Enter the code below."),
            _ => Local(culture, "فیلدهای مشخص‌شده را بررسی کنید.", "Check the highlighted fields.")
        };
        var form = forms.Create(HttpContext, culture, onHome, input,
            challengeId: result.Captcha is null ? input.CaptchaId : null, errors: result.Errors, notice: notice,
            useLocal: hasLocal || result.Captcha == CaptchaVerification.Unavailable, submitted: true);
        return await RenderAsync(form, StatusCodes.Status422UnprocessableEntity, ct);
    }

    [HttpGet("challenge/{id:length(48)}/{format}")]
    public IActionResult Challenge([FromRoute] string culture, string id, string format)
    {
        Response.Headers.CacheControl = "no-store";
        var code = captcha.GetDisplayCode(HttpContext, culture, id);
        if (code is null)
            return NotFound();
        return format switch
        {
            "image" => File(media.Image(code), "image/png"),
            "audio" => File(media.Audio(code), "audio/wav"),
            _ => NotFound()
        };
    }

    internal static string ReceiptKey(string culture, bool onHome) =>
        $"ContactReceipt:{culture}:{(onHome ? "home" : "page")}";

    private async Task<IActionResult> RenderAsync(ContactForm form, int status, CancellationToken ct)
    {
        Response.StatusCode = status;
        if (WantsFragment)
        {
            Response.Headers[FragmentHeader] = "1";
            return PartialView("_ContactForm", form);
        }

        if (form.OnHome)
            return View("~/Views/Home/Index.cshtml", await home.BuildAsync(await home.ReadAsync(form.Culture, ct), form, ct));
        return View("Index", new ContactPage(form, forms.Links(form.Culture)));
    }

    private static string Local(string culture, string fa, string en) => culture == "fa" ? fa : en;
}
