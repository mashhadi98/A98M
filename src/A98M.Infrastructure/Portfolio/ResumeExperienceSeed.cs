namespace A98M.Infrastructure.Portfolio;

internal sealed record ResumeExperienceSeed(
    int Number, string Culture, string Company, string[] Aliases, string Title,
    (int Year, int Month) Start, (int Year, int Month)? End,
    string Summary, string Details, string[] Technologies)
{
    public Guid Id => Guid.Parse(FormattableString.Invariant($"47b0ecce-4a46-425d-a6aa-{Number:D12}"));

    public static IReadOnlyList<ResumeExperienceSeed> Entries { get; } =
    [
        new(1, "fa", "ویرا امید", ["شرکت ویرا امید", "ویراامید", "Veera Omid"], "برنامه‌نویس ارشد", (1403, 10), null,
            "طراحی معماری بک‌اند و توسعهٔ هستهٔ پلتفرم پایش تصویری بالدرنگ مبتنی بر هوش مصنوعی.",
            """
            - معماری بک‌اند را با Clean Architecture و SOLID طراحی کردم و قراردادهای کدنویسی و رویه‌های مهندسی مشترک را برای تیم تعریف کردم.
            - پردازش رویدادهای هوش مصنوعی را از دریافت ناهمگام تا غنی‌سازی داده در سطح سناریو و اجرای اقدامات قابل پیکربندی طراحی کردم. اعلان‌ها، گزارش‌ها و به‌روزرسانی‌های بالدرنگ از همین جریان استفاده می‌کنند.
            - در طراحی سامانهٔ توزیع‌شده، احراز هویت، کنترل دسترسی مبتنی بر نقش و نگهداری بلندمدت کد را در نظر گرفتم. از ابزارهای هوش مصنوعی برای اعتبارسنجی تصمیمات معماری و ساده‌سازی منطق استفاده می‌کنم.
            """,
            [".NET 8", "C#", "ASP.NET Core", "FastEndpoints", "RabbitMQ", "MassTransit", "Redis", "SignalR", "gRPC", "EF Core", "MySQL", "MariaDB", "OIDC", "Zitadel", "RBAC"]),
        new(2, "fa", "صدگان", ["شرکت صدگان", "Sadgan"], "برنامه‌نویس ارشد", (1402, 4), (1403, 9),
            "توسعهٔ نرم‌افزار ERP و اپلیکیشن‌های بازاریابی و فروش، در کنار سفارشی‌سازی NopCommerce.",
            """
            - زیرساخت فرانت‌اند ERP را با Blazor و MVVM طراحی و پیاده‌سازی کردم و در بک‌اند از DDD استفاده کردم.
            - در ساخت دو اپلیکیشن بازاریابی و فروش با MAUI Blazor مشارکت کردم.
            - با FastEndpoints کار کردم و برای فرانت‌اند و بک‌اند تست‌های xUnit نوشتم.
            """,
            ["NopCommerce", "Blazor", "MAUI", "xUnit", "ABP", "DDD", ".NET 8", "Radzen Blazor"]),
        new(3, "fa", "تحقیق و توسعهٔ یسناپارس", ["تحقیق و توسعه یسناپارس", "شرکت تحقیق و توسعه یسناپارس", "یسناپارس", "YesnaPars"], "برنامه‌نویس", (1400, 6), (1402, 4),
            "توسعهٔ سامانه‌های مدیریت و ارزیابی عملکرد سازمانی و ارتقا به نقش برنامه‌نویس ارشد.",
            """
            - در توسعهٔ نرم‌افزار مدیریت پروژهٔ تسما و سامانهٔ ارزیابی عملکرد سازمان‌های دولتی مشارکت کردم. این سامانه‌ها شاخص‌های عملکرد، مستندات ارزیابی، تسک‌ها، هزینه‌ها و گزارش پیشرفت را پوشش می‌دهند.
            - روی نرم‌افزارهای مدیریت عملکرد کارکنان، عملکرد استراتژیک و ماژول هوش مصنوعی نیز کار کردم.
            """,
            ["AngularJS", ".NET Framework 4.7", "REST APIs"]),
        new(4, "fa", "فریلنسری", ["فریلنسر", "Freelancer", "Freelance"], "برنامه‌نویس", (1398, 6), (1400, 6),
            "تحویل پروژه‌های وب و منتورینگ توسعه‌دهندگان تازه‌کار برای اجرای پروژه‌های عملی.",
            """
            - در پروژه‌های نرم‌افزاری چند سازمان مشارکت کردم و برای راه‌اندازی سریع و ساختاریافتهٔ پروژه‌ها چارچوب توسعهٔ شخصی ساختم.
            - افزونه‌ها و بخش‌هایی از NopCommerce را سفارشی کردم و پروژه‌هایی با ASP.NET Core، Razor Pages، Vue.js و SQL Server توسعه دادم.
            """,
            ["ASP.NET Core", "SQL Server", "Vue.js", "Razor Pages", "NopCommerce"]),
        new(5, "fa", "مؤسسهٔ حسابداری رهیافت", ["موسسه حسابداری رهیافت", "رهیافت", "Rahyaft"], "برنامه‌نویس", (1397, 5), (1398, 6),
            "طراحی و توسعهٔ مستقل یک سامانهٔ تحت وب حسابداری سازمانی از ایده تا بهره‌برداری.",
            """
            - ماژول‌های مالی، فروش، حقوق و دستمزد، انبارداری و تولید را با ASP.NET MVC پیاده‌سازی کردم.
            - داده‌ها با SQL Server مدیریت شدند و برای تعاملات رابط کاربری از jQuery استفاده کردم.
            """,
            ["ASP.NET MVC", "SQL Server", "jQuery"]),
        new(6, "fa", "پارادایم", ["شرکت پارادایم", "Paradaim", "Paradigm"], "برنامه‌نویس", (1395, 3), (1397, 5),
            "شروع کار حرفه‌ای در توسعهٔ بک‌اند .NET و سپس مشارکت در چرخهٔ کامل توسعهٔ وب.",
            """
            - با C# و ASP.NET MVC نرم‌افزارهای تجاری تحت وب توسعه دادم و در بهبود رابط کاربری نقش داشتم.
            - با توسعه‌دهندگان ارشد در بازبینی کد، رفع اشکال، نگهداری و بهینه‌سازی عملکرد سامانه‌ها همکاری کردم.
            """,
            ["C#", "ASP.NET MVC", "SQL Server", "jQuery"]),
        new(7, "en", "Veera Omid", ["VeeraOmid", "Vira Omid"], ".NET Backend Developer", (2025, 1), null,
            "Design and develop the backend of an AI-powered video platform for real-time safety and operational monitoring.",
            """
            - Designed the backend with Clean Architecture and SOLID principles, and established common coding conventions and engineering practices.
            - Designed an event pipeline that consumes AI events asynchronously, enriches them for each scenario, and performs configurable actions such as notifications, reporting, and real-time updates.
            - Worked on distributed processing, real-time communication, and authentication and role-based access. I use AI-assisted tools to review architectural decisions and simplify complex logic.
            """,
            [".NET 8", "C#", "ASP.NET Core", "FastEndpoints", "RabbitMQ", "MassTransit", "Redis", "SignalR", "gRPC", "EF Core", "MySQL", "MariaDB", "OIDC", "Zitadel", "RBAC"]),
        new(8, "en", "Sadgan", ["Sadgan Company"], "Mid-Level Backend Developer", (2023, 5), (2024, 12),
            "Contributed to ERP and mobile applications for marketing and sales, and customized NopCommerce.",
            """
            - Designed and implemented the ERP frontend infrastructure with Blazor and MVVM, and applied DDD on the backend.
            - Helped build two Blazor MAUI applications for marketing and sales.
            - Used FastEndpoints and wrote frontend and backend tests with xUnit.
            """,
            ["NopCommerce", "Blazor", "MAUI", "xUnit", "ABP", "DDD", ".NET 8", "Radzen Blazor"]),
        new(9, "en", "YesnaPars Research and Development", ["YesnaPars", "Yesna Pars R&D"], "Mid-Level Backend Developer", (2021, 8), (2023, 8),
            "Built enterprise performance management software and was promoted to senior developer.",
            """
            - Contributed to Tesma project management and government performance evaluation software. The work covered performance indicators, supporting documentation, enterprise tasks, expenses, and reporting.
            - Also worked on employee and strategic performance management software and an AI module.
            """,
            ["AngularJS", ".NET Framework 4.7", "REST APIs"]),
        new(10, "en", "Freelancer", ["Freelance", "Self-employed"], "Mid-Level Backend Developer", (2019, 8), (2021, 8),
            "Delivered web projects for several organizations and mentored junior developers.",
            """
            - Built a reusable development framework by combining architectural approaches and design patterns.
            - Customized NopCommerce plugins and CMS components and delivered projects using ASP.NET Core, Razor Pages, Vue.js, and SQL Server.
            """,
            ["ASP.NET Core", "SQL Server", "Vue.js", "Razor Pages", "NopCommerce"]),
        new(11, "en", "Rahyaft Accounting Institute", ["Accounting institute Rahyaft", "Rahyaft", "Rahayaft"], "Mid-Level Backend Developer", (2018, 7), (2019, 8),
            "Independently designed and built a web-based enterprise accounting system from concept to production.",
            """
            - Implemented finance, sales, payroll, warehousing, and production modules in ASP.NET MVC.
            - Used SQL Server for data management and jQuery for interactive interfaces.
            """,
            ["ASP.NET MVC", "SQL Server", "jQuery"]),
        new(12, "en", "Paradaim", ["Paradigm"], "Junior Programmer", (2016, 6), (2018, 8),
            "Started in .NET backend development and transitioned into full-stack web development.",
            """
            - Built commercial web applications with C# and ASP.NET MVC and contributed to user interface improvements.
            - Collaborated with senior developers on code review, troubleshooting, maintenance, and performance optimization.
            """,
            ["C#", "ASP.NET MVC", "SQL Server", "jQuery"])
    ];
}
