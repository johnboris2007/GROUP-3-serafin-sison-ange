using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BCCCanteenSystem.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = true;
})
.AddEntityFrameworkStores<AppDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(dbContext);

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var role in new[] { "Admin", "Cashier" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Password galing sa config. Default lang sa Development.
    var adminPw = builder.Configuration["Seed:AdminPassword"];
    var cashierPw = builder.Configuration["Seed:CashierPassword"];
    if (app.Environment.IsDevelopment())
    {
        adminPw ??= "Admin123";
        cashierPw ??= "Cashier123";
    }

    async Task EnsureUser(string name, string? password, string role)
    {
        if (string.IsNullOrWhiteSpace(password)) return;
        if (await userManager.FindByNameAsync(name) != null) return;

        var user = new IdentityUser { UserName = name, Email = name + "@bcc.local", EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(user, role);
        else
            Console.WriteLine("Hindi nagawa ang user " + name + ": " + string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    await EnsureUser("admin", adminPw, "Admin");
    await EnsureUser("cashier", cashierPw, "Cashier");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();