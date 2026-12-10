namespace Core.DTO
{
    public class AgendamentoPreferenciaDTO
    {
        public uint IdAgendamento { get; set; }
        public string NomeProfissional { get; set; } = string.Empty;
        public IEnumerable<string> Servicos { get; set; } = [];
        public decimal PrecoTotal { get; set; }
        public uint DuracaoTotalEmMinutos { get; set; }
        public DateTime HorarioAtendimento { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
