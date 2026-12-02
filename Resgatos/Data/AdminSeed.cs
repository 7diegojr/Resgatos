using Microsoft.EntityFrameworkCore;
using Resgatos.Models;
using Resgatos.Services;

namespace Resgatos.Data;

// Garante que o único usuário administrador seja a Ana Cecília, automaticamente ao iniciar a aplicação.
// - Se ela ainda não existir, é criada (com a foto img/sobre/ana-cecilia.png).
// - Se ela já existir, NÃO é alterada: assim a senha, o nome e a foto que ela mudar pelo modal de perfil são mantidos.
// - Qualquer outro administrador (ex.: o antigo "Junin") é removido.
public static class AdminSeed
{
    private const string Nome = "Ana Cecília";
    private const string Email = "anadavidpires@icloud.com";   // sempre em minúsculas: o login compara em minúsculas
    private const string Senha = "resgatos123";
    private const string Foto = "img/sobre/ana-cecilia.png";   // arquivo de exemplo em wwwroot (o ExcluirArquivo nunca apaga fora de uploads/)

    public static async Task CriarAsync(AppDbContext context, AuthService auth)
    {
        // Remove todos os administradores que não são a Ana
        var outros = await context.UsuariosAdmin.Where(u => u.Email != Email).ToListAsync();
        if (outros.Count > 0)
        {
            context.UsuariosAdmin.RemoveRange(outros);
            await context.SaveChangesAsync();
            Console.WriteLine($"{outros.Count} administrador(es) antigo(s) removido(s).");
        }

        if (await context.UsuariosAdmin.AnyAsync(u => u.Email == Email)) return;

        context.UsuariosAdmin.Add(new UsuarioAdmin
        {
            Nome = Nome,
            Email = Email,
            SenhaHash = auth.GerarHash(Senha),
            FotoPerfil = Foto,
            Ativo = true
        });
        await context.SaveChangesAsync();

        Console.WriteLine($"Administrador '{Nome}' ({Email}) criado.");
    }
}