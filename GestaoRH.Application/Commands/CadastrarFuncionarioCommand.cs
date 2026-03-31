using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestaoRH.Application.Commands
{
    public class CadastrarFuncionarioCommand
    {
        public string Nome { get; set; } = string.Empty;
        public DateTime DataNascimento { get; set; }

        public bool IsValid(out List<string> errors)
        {
            errors = new();

            if (string.IsNullOrWhiteSpace(Nome))
                errors.Add("Nome é obrigatório.");

            if (DataNascimento > DateTime.Today)
                errors.Add("Data de nascimento não pode ser futura.");

            return errors.Count == 0;
        }
    }
}
