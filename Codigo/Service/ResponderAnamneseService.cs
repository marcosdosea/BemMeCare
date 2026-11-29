using Core;
using Core.DTO;
using Core.Service;
using Microsoft.EntityFrameworkCore;

namespace Service;

public class ResponderAnamneseService : IResponderAnamneseService
{
    private readonly BemMeCareContext context;

    public ResponderAnamneseService(BemMeCareContext context)
    {
        this.context = context;
    }

    public AnamneseServicoDTO? GetByAgendamento(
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
                item.IdEstabelecimento == idEstabelecimento);

        if (agendamento == null)
        {
            return null;
        }

        var agendamentoServico = agendamento.Agendamentoservicos.SingleOrDefault();
        if (agendamentoServico == null)
        {
            return null;
        }

        var servicoProfissional = context.Servicoprofissionals
            .AsNoTracking()
            .Include(item => item.IdServicoNavigation)
            .FirstOrDefault(item =>
                item.IdProfissional == agendamento.IdProfissional &&
                item.IdEstabelecimento == agendamento.IdEstabelecimento &&
                item.IdServico == agendamentoServico.IdServico &&
                item.ExigeAnamnese == 1);

        if (servicoProfissional == null ||
            string.IsNullOrWhiteSpace(servicoProfissional.FormAnamnese))
        {
            return null;
        }

        return new AnamneseServicoDTO
        {
            IdServico = servicoProfissional.IdServico,
            NomeServico = servicoProfissional.IdServicoNavigation.Nome,
            NomeProfissional = agendamento.Profissional.IdPessoaNavigation.Nome,
            UrlFormulario = servicoProfissional.FormAnamnese
        };
    }
}
