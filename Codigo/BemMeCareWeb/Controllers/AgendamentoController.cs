using Microsoft.AspNetCore.Authorization;
using BemMeCareWeb.Mappers;
using BemMeCareWeb.Models;
using Core.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BemMeCareWeb.Controllers
{
    [Authorize(Roles = "Administrador,Atendente,Profissional,Cliente")]
    public class AgendamentoController : Controller
    {
        // ID provisório que depois será obtido automaticamente pelo usuário logado no sistema
        private const uint idPessoaProvisorio = 1;
        private readonly IProfissionalService profissionalService;
        private readonly IAgendamentoService agendamentoService;
        private readonly IHorarioService horarioService;
        private readonly IPessoaService pessoaService;

        public AgendamentoController(IProfissionalService profissionalService, IAgendamentoService agendamentoService, IHorarioService horarioService, IPessoaService pessoaService)
        {
            this.profissionalService = profissionalService;
            this.agendamentoService = agendamentoService;
            this.horarioService = horarioService;
            this.pessoaService = pessoaService;
        }

        private uint? ObterIdEstabelecimentoPreferencia()
        {
            var id = HttpContext.Session.GetInt32("idEstabelecimentoPreferencia");
            return id.HasValue && id.Value > 0 ? (uint)id.Value : null;
        }

        // GET: Agendamento/Servico
        public ActionResult Servico(SelecaoAgendamentoViewModel selecao)
        {
            var idEstabelecimento = ObterIdEstabelecimentoPreferencia();
            if (idEstabelecimento is null)
            {
                return RedirectToAction("Index", "EstabelecimentoPreferencia");
            }

            var profissionalServico = profissionalService.GetServicosProfissionais(idEstabelecimento.Value);
            var agendamentoServicosViewModel = profissionalServico.ToViewModel();
            agendamentoServicosViewModel.Selecao = selecao;

            return View(agendamentoServicosViewModel);
        }

        // GET: Agendamento/Horario
        public ActionResult Horario(SelecaoAgendamentoViewModel selecao)
        {
            if (!ModelState.IsValid)
            {
                TempData["Erro"] = "Os dados informados são inválidos. Escolha os serviços novamente.";
                return RedirectToAction(nameof(Servico));
            }

            var idEstabelecimentoSessao = ObterIdEstabelecimentoPreferencia();
            if (idEstabelecimentoSessao is null)
            {
                return RedirectToAction("Index", "EstabelecimentoPreferencia");
            }
            uint idEstabelecimento = idEstabelecimentoSessao.Value;

            var hoje = DateOnly.FromDateTime(DateTime.Now);
            if (selecao.DataDoAgendamento is null || selecao.DataDoAgendamento < hoje)
            {
                selecao.DataDoAgendamento = hoje;
            }
            selecao.HorarioAgendamento = null;

            var selecaoDTO = selecao.ToEntity();

            if (!agendamentoService.ValidateProfissionalServicosAgendamento(selecaoDTO, idEstabelecimento))
            {
                TempData["Erro"] = "A seleção de serviços não é válida. Escolha novamente.";
                return RedirectToAction(nameof(Servico));
            }

            var viewModel = new AgendamentoHorarioViewModel
            {
                Selecao = selecao,
                NomeProfissional = pessoaService.GetNome(selecao.IdProfissional),
                DataLimiteInferior = hoje
            };

            var horariosProfissional = horarioService.GetByProfissionalNaData(selecao.IdProfissional, selecao.DataDoAgendamento.Value, idEstabelecimento);

            if (!horariosProfissional.Any())
            {
                viewModel.Mensagem = "O profissional não atende nesta data.";
                return View(viewModel);
            }

            var horariosDisponiveis = agendamentoService.GetHorariosDisponiveisProfissionalAgendamento(
                selecaoDTO, horariosProfissional, idEstabelecimento);

            viewModel.Horarios = horariosDisponiveis;

            if (!horariosDisponiveis.Any())
            {
                viewModel.Mensagem = "Não há horários disponíveis nesta data.";
            }

            return View(viewModel);

        }

        // GET: Agendamento/Resumo
        public ActionResult Resumo(SelecaoAgendamentoViewModel selecao)
        {
            if (!ModelState.IsValid)
            {
                TempData["Erro"] = "Os dados informados são inválidos. Escolha os serviços novamente.";
                return RedirectToAction(nameof(Servico));
            }

            var idEstabelecimentoSessao = ObterIdEstabelecimentoPreferencia();
            if (idEstabelecimentoSessao is null)
            {
                return RedirectToAction("Index", "EstabelecimentoPreferencia");
            }
            uint idEstabelecimento = idEstabelecimentoSessao.Value;

            var selecaoDTO = selecao.ToEntity();

            if (!agendamentoService.ValidateProfissionalServicosAgendamento(selecaoDTO, idEstabelecimento))
            {
                TempData["Erro"] = "A seleção de serviços não é válida. Escolha novamente.";
                return RedirectToAction(nameof(Servico));
            }

            if (selecao.DataDoAgendamento is null || selecao.HorarioAgendamento is null)
            {
                TempData["Erro"] = "Escolha a data e o horário do atendimento.";
                selecao.HorarioAgendamento = null;
                return RedirectToAction(nameof(Horario), selecao);
            }

            var horariosProfissional = horarioService.GetByProfissionalNaData(selecao.IdProfissional, selecao.DataDoAgendamento.Value, idEstabelecimento);

            var horarioDisponivel = horariosProfissional.Any()
                && agendamentoService
                    .GetHorariosDisponiveisProfissionalAgendamento(selecaoDTO, horariosProfissional, idEstabelecimento)
                    .Contains(selecao.HorarioAgendamento.Value);

            if (!horarioDisponivel)
            {
                TempData["Erro"] = "O horário escolhido não está mais disponível. Escolha outro.";
                selecao.HorarioAgendamento = null;
                return RedirectToAction(nameof(Horario), selecao);
            }

            var resumo = agendamentoService.GetResumoAgendamento(selecaoDTO, idEstabelecimento);
            var viewModel = resumo.ToViewModel();
            viewModel.Selecao = selecao;

            return View(viewModel);
        }

        // POST: AgendamentoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(SelecaoAgendamentoViewModel selecao)
        {
            if (!ModelState.IsValid
                || selecao.DataDoAgendamento is null
                || selecao.HorarioAgendamento is null)
            {
                TempData["Erro"] = "Os dados do agendamento são inválidos. Escolha novamente.";
                return RedirectToAction(nameof(Servico));
            }

            var idEstabelecimento = ObterIdEstabelecimentoPreferencia();
            if (idEstabelecimento is null)
            {
                return RedirectToAction("Index", "EstabelecimentoPreferencia");
            }

            var idPessoa = idPessoaProvisorio;
            var selecaoDTO = selecao.ToEntity();

            var resultado = agendamentoService.Create(selecaoDTO, idEstabelecimento.Value, idPessoa);

            // Sucesso: manda de volta para começo do processo de agendamento provisoriamente
            return RedirectToAction(nameof(Servico));
        }
    }
}
