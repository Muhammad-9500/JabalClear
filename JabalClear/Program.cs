using JabalClear.Services.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddJabalClearServices(builder.Configuration);

var app = builder.Build();
await app.InitializeJabalClearDatabaseAsync();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    var requestedLanguage = context.Request.Query["lang"].ToString();
    var language = requestedLanguage is "ar" or "en"
        ? requestedLanguage
        : context.Request.Cookies["jabalclear-language"] is "ar" ? "ar" : "en";

    if (requestedLanguage is "ar" or "en")
    {
        context.Response.Cookies.Append("jabalclear-language", language, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });
    }

    context.Items["JabalClearLanguage"] = language;
    await next();
});

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "landing",
    pattern: "",
    defaults: new { controller = "Home", action = "Index" })
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Shipments}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
