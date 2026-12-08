using BemMeCareWeb.Models;
using Core;
using Core.DTO;
using Mapster;

namespace BemMeCareWeb.Mappers;

public static class ExecutarProcedimentoMapper
{
    private static readonly TypeAdapterConfig Config = CriarConfiguracao();

    public static ExecutarProcedimentoViewModel ToExecutarProcedimentoViewModel(
        this ExecutarProcedimentoDTO executarProcedimento)
    {
        var viewModel = executarProcedimento.Adapt<ExecutarProcedimentoViewModel>(Config);
        viewModel.Historico = executarProcedimento.Historico
            .Select(atendimento => atendimento.Adapt<HistoricoAtendimentoViewModel>(Config))
            .ToList();
        return viewModel;
    }

    public static AnamneseLinkViewModel ToAnamneseLinkViewModel(this Servicoprofissional servicoProfissional)
    {
        return servicoProfissional.Adapt<AnamneseLinkViewModel>(Config);
    }

    public static IEnumerable<AnamneseLinkViewModel> ToAnamneseLinkViewModel(
        this IEnumerable<Servicoprofissional> servicosProfissionais)
    {
        return servicosProfissionais.Select(servicoProfissional => servicoProfissional.ToAnamneseLinkViewModel());
    }

    private static TypeAdapterConfig CriarConfiguracao()
    {
        var config = new TypeAdapterConfig();

        config.NewConfig<ExecutarProcedimentoDTO, ExecutarProcedimentoViewModel>()
            .Map(destino => destino.Anotacao, origem => origem.Observacoes)
            .Ignore(destino => destino.Historico)
            .Ignore(destino => destino.Anamneses);

        config.NewConfig<Servicoprofissional, AnamneseLinkViewModel>()
            .Map(destino => destino.NomeServico, origem => origem.IdServicoNavigation.Nome)
            .Map(destino => destino.Link, origem => origem.FormAnamnese);

        return config;
    }
}