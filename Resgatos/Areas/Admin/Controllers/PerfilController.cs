using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Resgatos.Data;
using Resgatos.Models;
using Resgatos.Services;

namespace Resgatos.Areas.Admin.Controllers;

// Perfil de quem está logado (modal aberto pela caixa do usuário na sidebar).
// Todas as actions respondem JSON porque o modal envia por fetch (sem recarregar a página):
//   { ok: true, mensagem, ... }  ou  { ok: false, erros: { Campo: "mensagem" }, mensagem }.
// Só mexe no usuário do próprio cookie: o id vem do "crachá" do login, nunca de um campo do formulário.
public class PerfilController : AdminBaseController
{
    public const int SenhaMinima = 8;
    public const int SenhaMaxima = 100;
    public const int EmailMaximo = 150;
    public const int NomeMinimo = 2;
    public const int NomeMaximo = 150;

    private readonly AppDbContext _context;
    private readonly AuthService _auth;
    private readonly UploadService _upload;

    public PerfilController(AppDbContext context, AuthService auth, UploadService upload)
    {
        _context = context;
        _auth = auth;
        _upload = upload;
    }

    // =====================================================================
    // FOTO: adicionar / trocar
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Foto(IFormFile foto)
    {
        var usuario = await UsuarioAtualAsync();
        if (usuario == null) return SessaoInvalida();

        if (foto == null || foto.Length == 0)
            return Erro("Foto", "Escolha uma imagem.");

        var erroFoto = await _upload.ValidarAsync(foto);
        if (erroFoto != null)
            return Erro("Foto", $"\"{Path.GetFileName(foto.FileName)}\": {erroFoto}");

        var fotoAntiga = usuario.FotoPerfil;
        var fotoNova = await _upload.SalvarFotoPerfilAsync(foto);

        usuario.FotoPerfil = fotoNova;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch
        {
            // Não deixa a foto órfã no disco se o banco falhar
            _upload.ExcluirArquivo(fotoNova);
            throw;
        }

        _upload.ExcluirArquivo(fotoAntiga);
        await AtualizarSessaoAsync(usuario);

        return Json(new { ok = true, foto = Url.Content("~/" + fotoNova), mensagem = "Foto atualizada." });
    }

    // =====================================================================
    // FOTO: remover (volta a aparecer a inicial do nome)
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoverFoto()
    {
        var usuario = await UsuarioAtualAsync();
        if (usuario == null) return SessaoInvalida();

        var fotoAntiga = usuario.FotoPerfil;
        usuario.FotoPerfil = null;
        await _context.SaveChangesAsync();

        _upload.ExcluirArquivo(fotoAntiga);
        await AtualizarSessaoAsync(usuario);

        return Json(new { ok = true, foto = (string)null, mensagem = "Foto removida." });
    }

    // =====================================================================
    // NOME
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Nome(string nome)
    {
        var usuario = await UsuarioAtualAsync();
        if (usuario == null) return SessaoInvalida();

        // Tira espaços das pontas e junta espaços repetidos ("Ana   Cecília" vira "Ana Cecília")
        nome = Regex.Replace((nome ?? string.Empty).Trim(), @"\s+", " ");

        string erro = null;
        if (nome.Length == 0)
            erro = "Informe o nome.";
        else if (nome.Length < NomeMinimo)
            erro = $"O nome precisa ter pelo menos {NomeMinimo} caracteres.";
        else if (nome.Length > NomeMaximo)
            erro = $"O nome pode ter no máximo {NomeMaximo} caracteres.";
        else if (!nome.Any(char.IsLetter))
            erro = "Informe um nome válido.";
        else if (nome == usuario.Nome)
            erro = "Este já é o seu nome atual.";

        if (erro != null) return Erro("Nome", erro);

        usuario.Nome = nome;
        await _context.SaveChangesAsync();
        await AtualizarSessaoAsync(usuario);

        return Json(new { ok = true, nome = usuario.Nome, mensagem = "Nome atualizado." });
    }

    // =====================================================================
    // E-MAIL
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Email(string email)
    {
        var usuario = await UsuarioAtualAsync();
        if (usuario == null) return SessaoInvalida();

        // O login compara em minúsculas, então o e-mail é sempre guardado em minúsculas
        email = (email ?? string.Empty).Trim().ToLowerInvariant();

        string erro = null;
        if (email.Length == 0)
            erro = "Informe o e-mail.";
        else if (email.Length > EmailMaximo)
            erro = $"O e-mail pode ter no máximo {EmailMaximo} caracteres.";
        else if (!EmailValido(email))
            erro = "Informe um e-mail válido.";
        else if (email == usuario.Email.ToLowerInvariant())
            erro = "Este já é o seu e-mail atual.";
        else if (await _context.UsuariosAdmin.AnyAsync(u => u.Email == email && u.IdUsuarioAdmin != usuario.IdUsuarioAdmin))
            erro = "Já existe uma conta com este e-mail.";

        if (erro != null) return Erro("Email", erro);

        usuario.Email = email;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Duas pessoas gravando o mesmo e-mail ao mesmo tempo: o índice único do banco barra a segunda
            return Erro("Email", "Já existe uma conta com este e-mail.");
        }

        await AtualizarSessaoAsync(usuario);

        return Json(new { ok = true, email = usuario.Email, mensagem = "E-mail atualizado." });
    }

    // =====================================================================
    // SENHA: pede a senha atual e a nova
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Senha(string senhaAtual, string novaSenha)
    {
        var usuario = await UsuarioAtualAsync();
        if (usuario == null) return SessaoInvalida();

        // Senha não leva Trim: espaços fazem parte dela
        senhaAtual ??= string.Empty;
        novaSenha ??= string.Empty;

        var erros = new Dictionary<string, string>();

        if (senhaAtual.Length == 0)
            erros["SenhaAtual"] = "Informe a senha atual.";
        else if (!_auth.SenhaConfere(usuario, senhaAtual))
            erros["SenhaAtual"] = "Senha atual incorreta.";

        if (novaSenha.Length == 0)
            erros["NovaSenha"] = "Informe a nova senha.";
        else if (novaSenha.Length < SenhaMinima)
            erros["NovaSenha"] = $"A nova senha precisa ter pelo menos {SenhaMinima} caracteres.";
        else if (novaSenha.Length > SenhaMaxima)
            erros["NovaSenha"] = $"A nova senha pode ter no máximo {SenhaMaxima} caracteres.";
        else if (!novaSenha.Any(char.IsLetter) || !novaSenha.Any(char.IsDigit))
            erros["NovaSenha"] = "A nova senha precisa ter pelo menos uma letra e um número.";
        else if (novaSenha == senhaAtual)
            erros["NovaSenha"] = "A nova senha deve ser diferente da atual.";

        if (erros.Count > 0)
            return Json(new { ok = false, erros });

        usuario.SenhaHash = _auth.GerarHash(novaSenha);
        await _context.SaveChangesAsync();

        return Json(new { ok = true, mensagem = "Senha alterada com sucesso." });
    }

    // ---------------------------------------------------------------------
    // Auxiliares
    // ---------------------------------------------------------------------

    // O usuário do cookie, direto do banco (o cookie pode estar desatualizado). null = sessão inválida.
    private async Task<UsuarioAdmin> UsuarioAtualAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;

        return await _context.UsuariosAdmin.FirstOrDefaultAsync(u => u.IdUsuarioAdmin == id && u.Ativo);
    }

    // Reescreve o cookie com os dados novos (e-mail e foto), para a sidebar refletir a mudança em qualquer página
    private Task AtualizarSessaoAsync(UsuarioAdmin usuario)
    {
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            _auth.CriarPrincipal(usuario));
    }

    private IActionResult Erro(string campo, string mensagem)
    {
        return Json(new { ok = false, erros = new Dictionary<string, string> { [campo] = mensagem } });
    }

    private IActionResult SessaoInvalida()
    {
        return Json(new { ok = false, mensagem = "Sua sessão expirou. Atualize a página e entre de novo." });
    }

    // Formato básico: algo@dominio.com (sem espaços, com ponto no domínio e sem partes vazias)
    private static bool EmailValido(string email)
    {
        if (email.Contains(' ') || !new EmailAddressAttribute().IsValid(email)) return false;

        var dominio = email[(email.LastIndexOf('@') + 1)..];
        return dominio.Contains('.') && dominio.Split('.').All(parte => parte.Length > 0);
    }
}
