var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// A API sobe em http://localhost:5186 com o perfil "http" dela; o valor
// versionado em appsettings.json (ApiSettings:BaseUrl) aponta para lá,
// então o fluxo local funciona sem configuração manual. Em outro ambiente,
// sobrescreva com a variável ApiSettings__BaseUrl.
var apiUrl = builder.Configuration.GetValue<string>("ApiSettings:BaseUrl")
             ?? "http://localhost:5186";

builder.Services.AddHttpClient("ApiClient", client =>
{
    client.BaseAddress = new Uri(apiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");
app.UseRouting();
app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
