using BemMeCareWeb.Models;
using Core;
using Mapster;

namespace BemMeCareWeb.Mappers;

public static class ExecutarProcedimentoMapper
{
    private static readonly TypeAdapterConfig Config = CriarConfiguracao();

    public static ExecutarProcedimentoViewModel ToExecutarProcedimentoViewModel(this Agendamento agendamento)
    {
        return agendamento.Adapt<ExecutarProcedimentoViewModel>(Config);
    }

    public static HistoricoAtendimentoViewModel ToHistoricoViewModel(this Agendamento agendamento)
    {
        return agendamento.Adapt<HistoricoAtendimentoViewModel>(Config);
    }

    public static IEnumerable<HistoricoAtendimentoViewModel> ToHistoricoViewModel(
        this IEnumerable<Agendamento> agendamentos)
    {
        return agendamentos.Select(agendamento => agendamento.ToHistoricoViewModel());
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

        config.NewConfig<Agendamento, ExecutarProcedimentoViewModel>()
            .Map(destino => destino.IdAgendamento, origem => origem.Id)
            .Map(destino => destino.NomeCliente, origem => origem.IdPessoaClienteNavigation.Nome)
            .Map(
                destino => destino.NomesServicos,
                origem => string.Join(
                    ", ",
                    origem.Agendamentoservicos.Select(agendamentoServico =>
                        agendamentoServico.IdServicoNavigation.Nome)))
            .Map(destino => destino.Anotacao, origem => origem.Observacoes)
            .Ignore(destino => destino.Historico)
            .Ignore(destino => destino.Anamneses);

        config.NewConfig<Agendamento, HistoricoAtendimentoViewModel>()
            .Map(destino => destino.Data, origem => origem.DataHoraAtendimento)
            .Map(
                destino => destino.Servicos,
                origem => string.Join(
                    ", ",
                    origem.Agendamentoservicos.Select(agendamentoServico =>
                        agendamentoServico.IdServicoNavigation.Nome)))
            .Map(destino => destino.Anotacao, origem => origem.Observacoes);

        config.NewConfig<Servicoprofissional, AnamneseLinkViewModel>()
            .Map(destino => destino.NomeServico, origem => origem.IdServicoNavigation.Nome)
            .Map(destino => destino.Link, origem => origem.FormAnamnese);

        return config;
    }
}