using Core.DTO;

namespace Core.Service;

public interface IResponderAnamneseService
{
    /// <summary>
    /// Retorna nulo quando o agendamento não existe, não pertence ao cliente informado
    /// ou não possui um formulário de anamnese configurado.
    /// </summary>
    AnamneseServicoDTO? GetByAgendamento(
        uint idAgendamento,
        uint idPessoaCliente,
        uint idEstabelecimento);
}
