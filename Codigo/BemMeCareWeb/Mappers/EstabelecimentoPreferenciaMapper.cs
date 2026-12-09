using BemMeCareWeb.Models;
using Core;

namespace BemMeCareWeb.Mappers;

public static class EstabelecimentoPreferenciaMapper
{
    public static EstabelecimentoPreferenciaViewModel ToPreferenciaViewModel(this Estabelecimento estabelecimento)
    {
        return new EstabelecimentoPreferenciaViewModel
        {
            IdEstabelecimento = estabelecimento.Id,
            NomeEstabelecimento = estabelecimento.Nome,
            NomeDono = estabelecimento.IdPessoaNavigation?.Nome,
            Rua = estabelecimento.Rua,
            Cidade = estabelecimento.Cidade,
            Estado = estabelecimento.Estado,
            Foto = estabelecimento.Foto
        };
    }

    public static IEnumerable<EstabelecimentoPreferenciaViewModel> ToPreferenciaViewModel(this IEnumerable<Estabelecimento> estabelecimentos)
    {
        return estabelecimentos.Select(e => e.ToPreferenciaViewModel());
    }
}
