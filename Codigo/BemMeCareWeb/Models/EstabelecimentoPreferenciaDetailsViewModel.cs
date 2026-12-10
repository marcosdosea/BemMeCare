using Core.DTO;

namespace BemMeCareWeb.Models;

public class EstabelecimentoPreferenciaDetailsViewModel
{
    public uint IdEstabelecimento { get; set; }
    public string? NomeEstabelecimento { get; set; }
    public IEnumerable<AgendamentoPreferenciaDTO> Agendamentos { get; set; } = [];
    public HashSet<uint> IdsAgendamentosComAnamnese { get; set; } = [];
}
