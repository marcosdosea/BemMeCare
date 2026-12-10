using Core;
using Core.DTO;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service;

public class ResponderAnamneseService : IResponderAnamneseService
{
    private const string StatusAgendamentoCancelado = "CA";

    private readonly BemMeCareContext context;

    public ResponderAnamneseService(BemMeCareContext context)
    {
        this.context = context;
    }

    public IEnumerable<AnamneseServicoDTO> GetByAgendamento(
        uint idAgendamento,
        uint idPessoaCliente,
        uint idEstabelecimento)
    {
        var agendamento = context.Agendamentos
            .AsNoTracking()
            .Include(item => item.Agendamentoservicos)
            .Include(item => item.Profissional)
                .ThenInclude(item => item.IdPessoaNavigation)
            .FirstOrDefault(item =>
                item.Id == idAgendamento &&
                item.IdPessoaCliente == idPessoaCliente &&
                item.IdEstabelecimento == idEstabelecimento &&
                item.StatusAgendamento != StatusAgendamentoCancelado);

        if (agendamento == null)
        {
            return [];
        }

        var idsServicos = agendamento.Agendamentoservicos
            .Select(item => item.IdServico)
            .ToList();
        if (idsServicos.Count == 0)
        {
            return [];
        }

        return context.Servicoprofissionals
            .AsNoTracking()
            .Include(item => item.IdServicoNavigation)
            .Where(item =>
                item.IdProfissional == agendamento.IdProfissional &&
                item.IdEstabelecimento == agendamento.IdEstabelecimento &&
                idsServicos.Contains(item.IdServico) &&
                item.ExigeAnamnese == 1)
            .ToList()
            .Where(item => !string.IsNullOrWhiteSpace(item.FormAnamnese))
            .Select(item => new AnamneseServicoDTO
            {
                IdServico = item.IdServico,
                NomeServico = item.IdServicoNavigation.Nome,
                NomeProfissional = agendamento.Profissional.IdPessoaNavigation.Nome,
                UrlFormulario = item.FormAnamnese
            })
            .ToList();
    }

    public IEnumerable<uint> GetIdsAgendamentosComAnamnese(
        IEnumerable<uint> idsAgendamentos,
        uint idPessoaCliente,
        uint idEstabelecimento)
    {
        var ids = idsAgendamentos.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var configuracoes = context.Agendamentos
            .AsNoTracking()
            .Where(item =>
                ids.Contains(item.Id) &&
                item.IdPessoaCliente == idPessoaCliente &&
                item.IdEstabelecimento == idEstabelecimento &&
                item.StatusAgendamento != StatusAgendamentoCancelado)
            .SelectMany(item => item.Agendamentoservicos.Select(agendamentoServico => new
            {
                item.Id,
                item.IdProfissional,
                item.IdEstabelecimento,
                agendamentoServico.IdServico
            }))
            .Join(
                context.Servicoprofissionals
                    .AsNoTracking()
                    .Where(item => item.ExigeAnamnese == 1),
                agendamentoServico => new
                {
                    agendamentoServico.IdProfissional,
                    agendamentoServico.IdEstabelecimento,
                    agendamentoServico.IdServico
                },
                servicoProfissional => new
                {
                    servicoProfissional.IdProfissional,
                    servicoProfissional.IdEstabelecimento,
                    servicoProfissional.IdServico
                },
                (agendamentoServico, servicoProfissional) => new
                {
                    agendamentoServico.Id,
                    servicoProfissional.FormAnamnese
                })
            .ToList();

        return configuracoes
            .Where(item => !string.IsNullOrWhiteSpace(item.FormAnamnese))
            .Select(item => item.Id)
            .Distinct()
            .ToList();
    }
}
