namespace Core.Service;

public interface IPessoaService
{
    uint Create(Pessoa pessoa);
    void Edit(Pessoa pessoa);
    void Delete(uint id);
    Pessoa? Get(uint id);
    IEnumerable<Pessoa> GetAll();
    IEnumerable<Pessoa> GetByNome(string nome);

    string GetNome(uint id);

    bool ExistsByEmail(string email, uint? id = null);
    bool ExistsByCpf(string cpf, uint? id = null);
    bool ExistsByTelefone(string telefone, uint? id = null);
}