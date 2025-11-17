using Microsoft.Maui.Controls;
using MySql.Data.MySqlClient;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CalymarApp
{
    public partial class RegistroPage : ContentPage
    {
        string connectionString =
        "Server=127.0.0.1;Database=controlhorarios_calymar;Uid=appcut;Pwd=;AllowPublicKeyRetrieval=True;";



        public RegistroPage()
        {
            InitializeComponent();
        }


        // VALIDACIONES

        private bool EsCorreoValido(string correo)
        {
            string pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(correo, pattern);
        }

        private bool EsContrasenaValida(string pass)
        {
            return pass.Length >= 7;
        }


        // REGISTRAR USUARIO

        private async void RegistrarUsuario_Clicked(object sender, EventArgs e)
        {
            string codigo = codigoEntry.Text?.Trim();
            string nombre = nombreEntry.Text?.Trim();
            string correo = correoEntry.Text?.Trim();
            string pass = passwordEntry.Text?.Trim();
            string rol = rolPicker.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(codigo) ||
                string.IsNullOrWhiteSpace(nombre) ||
                !EsCorreoValido(correo) ||
                !EsContrasenaValida(pass) ||
                string.IsNullOrWhiteSpace(rol))
            {
                await DisplayAlert("Error", "Complete todos los campos con datos válidos.", "OK");
                return;
            }

            string passHash = ComputeSha256Hash(pass);

            try
            {
                using var conn = new MySqlConnection(connectionString);
                await conn.OpenAsync();

                // Tabla empleado
                string qe = @"INSERT INTO empleado 
                              (CodigoEmpleado, NombreCompleto, Correo, Puesto)
                              VALUES (@codigo, @nombre, @correo, @puesto)";

                using (var cmd = new MySqlCommand(qe, conn))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigo);
                    cmd.Parameters.AddWithValue("@nombre", nombre);
                    cmd.Parameters.AddWithValue("@correo", correo);
                    cmd.Parameters.AddWithValue("@puesto", rol);
                    await cmd.ExecuteNonQueryAsync();
                }

                // Tabla usuariosistema
                string qu = @"INSERT INTO usuariosistema
                              (CodigoEmpleado, Username, PasswordHash, Rol)
                              VALUES (@codigo, @username, @pass, @rol)";

                using (var cmd = new MySqlCommand(qu, conn))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigo);
                    cmd.Parameters.AddWithValue("@username", nombre);
                    cmd.Parameters.AddWithValue("@pass", passHash);
                    cmd.Parameters.AddWithValue("@rol", rol);
                    await cmd.ExecuteNonQueryAsync();
                }

                await DisplayAlert("Éxito", "Usuario registrado correctamente.", "OK");
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error de conexión", ex.Message, "OK");
            }
        }



        // HASH SHA-256

        private string ComputeSha256Hash(string raw)
        {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
            StringBuilder sb = new();
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
