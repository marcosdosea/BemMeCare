using Core.DTO;

namespace Core.Service;

public interface IResponderAnamneseService
{
    /// <summary>
    /// Retorna os formulários de anamnese configurados para os serviços do agendamento.
    /// Retorna uma coleção vazia quando o agendamento não existe, não pertence ao cliente
    /// informado, está cancelado ou não possui formulários configurados.
    /// </summary>
    IEnumerable<AnamneseServicoDTO> GetByAgendamento(
        uint idAgendamento,
        uint idPessoaCliente,
        uint idEstabelecimento);

    IEnumerable<uint> GetIdsAgendamentosComAnamnese(
        IEnumerable<uint> idsAgendamentos,
        uint idPessoaCliente,
        uint idEstabelecimento);
}
