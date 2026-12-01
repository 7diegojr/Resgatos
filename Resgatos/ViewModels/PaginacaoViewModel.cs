namespace Resgatos.ViewModels;

// Dados da paginação das páginas públicas (Adoções e Transparência). Usado pelo partial _Paginacao.
public class PaginacaoViewModel
{
    public int Pagina { get; set; } = 1;
    public int TotalPaginas { get; set; } = 1;

    // Devolve o endereço de uma página já com os filtros aplicados (ex.: /Home/Adocoes?sexos=Femea&pagina=2)
    public Func<int, string> LinkPara { get; set; } = _ => "#";
}
