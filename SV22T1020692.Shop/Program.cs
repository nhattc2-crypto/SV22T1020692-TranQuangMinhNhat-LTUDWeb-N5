using SV22T1020692.DataLayers.Interfaces;
using SV22T1020692.DataLayers.SQLServer;
using SV22T1020692.BusinessLayers; 

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

//da them dung de dang nhap
builder.Services.AddSession();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

//da them
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

SV22T1020692.BusinessLayers.Configuration.Initialize(
    builder.Configuration.GetConnectionString("LiteCommerceDB")!
);

app.Run();