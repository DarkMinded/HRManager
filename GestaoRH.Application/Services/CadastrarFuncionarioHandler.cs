using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GestaoRH.Application.Commands;
using GestaoRH.Domain.Entities;
using GestaoRH.Domain.Interfaces;

namespace GestaoRH.Application.Services
{
    public class CadastrarFuncionarioHandler
    {
        private readonly IFuncionarioRepository _repository;

        public CadastrarFuncionarioHandler(IFuncionarioRepository repository)
        {
            _repository = repository;
        }

        public async Task<(bool sucesso, List<string> errors)> HandleAsync(CadastrarFuncionarioCommand command)
        {
            if (!command.IsValid(out var errors))
                return (false, errors);

            var funcionario = new Funcionario(
                nome: command.Nome,
                email: command.Email,
                dataNascimento: command.DataNascimento
            );

            await _repository.AdicionarAsync(funcionario);
            return (true, []);
        }
    }
}
