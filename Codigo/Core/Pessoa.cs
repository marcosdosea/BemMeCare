using System;
using System.Collections.Generic;

namespace Core;

public partial class Pessoa
{
    public uint Id { get; set; }

    public string Nome { get; set; } = null!;

    public string? Email { get; set; }

    public string? Senha { get; set; }

    public string? Cpf { get; set; }

    public string Telefone { get; set; } = null!;

    public DateTime? DataDeNascimento { get; set; }

    public string? Cor { get; set; }

    public string? Genero { get; set; }

    public string? Sexualidade { get; set; }

    public byte[]? Foto { get; set; }

    public string? Cep { get; set; }

    public string? Rua { get; set; }

    public string? Bairro { get; set; }

    public string? Numero { get; set; }

    public string? Complemento { get; set; }

    public string? Cidade { get; set; }

    public string? Estado { get; set; }

    public string? IdIdentity { get; set; }

    public virtual ICollection<Agendamento> AgendamentoIdPessoaClienteNavigations { get; set; } = new List<Agendamento>();

    public virtual ICollection<Agendamento> AgendamentoIdPessoaMarcouNavigations { get; set; } = new List<Agendamento>();

    public virtual ICollection<Estabelecimento> Estabelecimentos { get; set; } = new List<Estabelecimento>();

    public virtual ICollection<Profissional> Profissionals { get; set; } = new List<Profissional>();

    public virtual ICollection<Estabelecimento> IdEstabelecimentos { get; set; } = new List<Estabelecimento>();
}
