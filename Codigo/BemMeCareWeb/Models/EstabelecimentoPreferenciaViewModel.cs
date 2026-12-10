using System.ComponentModel.DataAnnotations;

namespace BemMeCareWeb.Models;

public class EstabelecimentoPreferenciaViewModel
{
    [Key]
    [Required(ErrorMessage = "Código do estabelecimento é obrigatório")]
    [Range(1, uint.MaxValue, ErrorMessage = "Código do estabelecimento inválido")]
    public uint IdEstabelecimento { get; set; }

    public string? NomeEstabelecimento { get; set; }

    public string? NomeDono { get; set; }

    public string? Rua { get; set; }

    public string? Cidade { get; set; }

    public string? Estado { get; set; }

    public byte[]? Foto { get; set; }
}
