using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Resgatos.Data;
using Resgatos.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuração do Entity Framework Core com MySQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Serviço de login do admin (validação de senha e geração de hash)
builder.Services.AddScoped<AuthService>();

// Upload e exclusão das fotos dos animais (wwwroot/uploads/animais)
builder.Services.AddScoped<UploadService>();

// Autenticação por cookie (só o admin tem login; não há cadastro de usuários)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/admin/conta/login";       // para onde manda quem não está logado
        options.Cookie.Name = "Resgatos.Admin";
        options.Cookie.HttpOnly = true;                  // JavaScript não consegue ler o cookie
        options.Cookie.SameSite = SameSiteMode.Lax;
        // Em produção o cookie só trafega por HTTPS; no desenvolvimento (http://localhost) aceita os dois
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(3);   // expira após 3 dias sem uso
        options.SlidingExpiration = true;                // renovada enquanto a pessoa usa o painel
    });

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

app.UseAuthentication(); // descobre QUEM é a pessoa (lê o cookie); precisa vir antes da autorização
app.UseAuthorization();  // decide se essa pessoa PODE acessar (o [Authorize])

// Rota da Area Admin: "/admin" cai em Areas/Admin/Controllers/DashboardController.
// Precisa vir ANTES da rota padrão.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Criação automática do banco de dados e das tabelas
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await context.Database.EnsureCreatedAsync();

    // O EnsureCreated só cria o banco quando ele não existe: não adiciona colunas novas em um banco que já existe.
    // Este ajuste (idempotente) cria as colunas que foram adicionadas depois, como a da lixeira.
    await SchemaAjustes.GarantirColunasAsync(context);

    // Seeds: rodam sempre que a aplicação inicia (dotnet watch run). Todas são idempotentes:
    // não duplicam nada se os dados já existirem.

    // Administrador único (Ana Cecília, anadavidpires@icloud.com): é criada se ainda não existir; os demais admins são removidos.
    await AdminSeed.CriarAsync(context, scope.ServiceProvider.GetRequiredService<AuthService>());

    // Animais do Resgatos (dados oficiais). Idempotente: cria a seed se a tabela estiver vazia e, se já houver animais,
    // só atualiza a cor genérica antiga e as fotos da seed (img/adocoes/). Não apaga nem duplica nada.
    await DadosDeTeste.PopularAnimaisAsync(context);

    // 5 animais já adotados (Amadeu, Chico, Misty, Jorge e Daisy), com os dados da adoção (Amadeu e Daisy com termo de exemplo). Só cria os que ainda não existem.
    await DadosDeTeste.PopularAdotadosAsync(context, app.Environment);

    // Dados de teste da Transparência (TEMPORÁRIO: remover quando o CRUD da Sprint 15 existir).
    // Não faz nada se já houver lançamentos.
    await DadosDeTeste.PopularTransparenciaAsync(context);
}

app.Run();