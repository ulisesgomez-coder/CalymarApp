using Microsoft.Maui.Controls;
using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CalymarApp
{
    public partial class MainPage : ContentPage
    {
        string connectionString =
        "Server=127.0.0.1;Database=controlhorarios_calymar;Uid=appcut;Pwd=;AllowPublicKeyRetrieval=True;";

        public MainPage()
        {
            InitializeComponent();
        }


        // VALIDACIONES


        private bool EsCorreoValido(string correo)
        {
            if (string.IsNullOrWhiteSpace(correo))
                return false;

            string pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(correo, pattern);
        }

        private bool EsContrasenaValida(string pass)
        {
            return !string.IsNullOrWhiteSpace(pass) && pass.Length >= 7;
        }


        // VALIDAR USUARIO EN BASE DE DATOS


        private async Task<string> ValidarUsuarioAsync(string codigo, string correo, string password)
        {
            try
            {
                using var conn = new MySqlConnection(connectionString);
                await conn.OpenAsync();

                string query = @"SELECT e.Correo, u.PasswordHash
                                 FROM empleado e
                                 INNER JOIN usuariosistema u 
                                    ON e.CodigoEmpleado = u.CodigoEmpleado
                                 WHERE e.CodigoEmpleado = @codigo";

                using var cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);

                using var reader = await cmd.ExecuteReaderAsync();

                if (!reader.Read())
                    return "CodigoIncorrecto"; // ❌ No existe el empleado

                string correoDB = reader.GetString("Correo");
                string passwordHashDB = reader.GetString("PasswordHash");

                if (!correo.Equals(correoDB, StringComparison.OrdinalIgnoreCase))
                    return "CorreoIncorrecto"; // ❌ El correo no coincide

                string passHashIngresada = ComputeSha256Hash(password);

                if (passHashIngresada != passwordHashDB)
                    return "PasswordIncorrecta"; //Contraseña incorrecta

                return "OK"; //Usuario válido
            }
            catch
            {
                return "ErrorDB"; //Error de conexión
            }
        }


        // REGISTRAR ENTRADA


        private async void RegistrarEntrada_Clicked(object sender, EventArgs e)
        {
            string codigo = codigoEntry.Text?.Trim();
            string correo = correoEntry.Text?.Trim();
            string pass = passwordEntry.Text?.Trim();

            if (string.IsNullOrWhiteSpace(codigo) ||
                string.IsNullOrWhiteSpace(correo) ||
                string.IsNullOrWhiteSpace(pass))
            {
                await DisplayAlert("Error", "Debe ingresar código, correo y contraseña.", "OK");
                return;
            }

            if (!EsCorreoValido(correo))
            {
                await DisplayAlert("Error", "Formato de correo inválido.", "OK");
                return;
            }

            string resultado = await ValidarUsuarioAsync(codigo, correo, pass);

            switch (resultado)
            {
                case "CodigoIncorrecto":
                    await DisplayAlert("Error", "No existe un usuario con ese código.", "OK");
                    return;

                case "CorreoIncorrecto":
                    await DisplayAlert("Error", "El correo no coincide con el usuario registrado.", "OK");
                    return;

                case "PasswordIncorrecta":
                    await DisplayAlert("Error", "Contraseña incorrecta.", "OK");
                    return;

                case "ErrorDB":
                    await DisplayAlert("Error", "Error al validar usuario.", "OK");
                    return;
            }

            //Usuario válido: Registrar Entrada
            try
            {
                using var conn = new MySqlConnection(connectionString);
                await conn.OpenAsync();

                string query = @"INSERT INTO acceso 
                                 (CodigoEmpleado, FechaHora, TipoAcceso, Resultado)
                                 VALUES (@codigo, NOW(), 'Entrada', 'Exitoso')";

                using var cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                await cmd.ExecuteNonQueryAsync();

                await DisplayAlert("Éxito", "Entrada registrada correctamente.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error de conexión", ex.Message, "OK");
            }
        }


        // REGISTRAR SALIDA


        private async void RegistrarSalida_Clicked(object sender, EventArgs e)
        {
            string codigo = codigoEntry.Text?.Trim();
            string correo = correoEntry.Text?.Trim();
            string pass = passwordEntry.Text?.Trim();

            if (string.IsNullOrWhiteSpace(codigo) ||
                string.IsNullOrWhiteSpace(correo) ||
                string.IsNullOrWhiteSpace(pass))
            {
                await DisplayAlert("Error", "Debe ingresar código, correo y contraseña.", "OK");
                return;
            }

            if (!EsCorreoValido(correo))
            {
                await DisplayAlert("Error", "Formato de correo inválido.", "OK");
                return;
            }

            string resultado = await ValidarUsuarioAsync(codigo, correo, pass);

            switch (resultado)
            {
                case "CodigoIncorrecto":
                    await DisplayAlert("Error", "No existe un usuario con ese código.", "OK");
                    return;

                case "CorreoIncorrecto":
                    await DisplayAlert("Error", "El correo no coincide con el usuario registrado.", "OK");
                    return;

                case "PasswordIncorrecta":
                    await DisplayAlert("Error", "Contraseña incorrecta.", "OK");
                    return;

                case "ErrorDB":
                    await DisplayAlert("Error", "Error al validar usuario.", "OK");
                    return;
            }

            // Usuario válido: Registrar salida
            try
            {
                using var conn = new MySqlConnection(connectionString);
                await conn.OpenAsync();

                string query = @"INSERT INTO acceso 
                                 (CodigoEmpleado, FechaHora, TipoAcceso, Resultado)
                                 VALUES (@codigo, NOW(), 'Salida', 'Exitoso')";

                using var cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                await cmd.ExecuteNonQueryAsync();

                await DisplayAlert("Éxito", "Salida registrada correctamente.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error de conexión", ex.Message, "OK");
            }
        }


        // ELIMINAR USUARIO


        private async void EliminarUsuario_Clicked(object sender, EventArgs e)
        {
            string codigo = codigoEntry.Text?.Trim();

            if (string.IsNullOrWhiteSpace(codigo))
            {
                await DisplayAlert("Error", "Ingrese el código del usuario a eliminar.", "OK");
                return;
            }

            bool confirmar = await DisplayAlert("Confirmar",
                $"¿Eliminar al usuario con código {codigo}?",
                "Sí", "No");

            if (!confirmar) return;

            try
            {
                using var conn = new MySqlConnection(connectionString);
                await conn.OpenAsync();

                // Borrar en acceso
                string deleteAcceso = "DELETE FROM acceso WHERE CodigoEmpleado=@codigo";
                using (var cmd = new MySqlCommand(deleteAcceso, conn))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigo);
                    await cmd.ExecuteNonQueryAsync();
                }

                // Borrar en usuariosistema
                string deleteUser = "DELETE FROM usuariosistema WHERE CodigoEmpleado=@codigo";
                using (var cmd = new MySqlCommand(deleteUser, conn))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigo);
                    await cmd.ExecuteNonQueryAsync();
                }

                // Borrar en empleado
                string deleteEmpleado = "DELETE FROM empleado WHERE CodigoEmpleado=@codigo";
                using (var cmd = new MySqlCommand(deleteEmpleado, conn))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigo);
                    int rows = await cmd.ExecuteNonQueryAsync();

                    if (rows > 0)
                        await DisplayAlert("Éxito", "Usuario eliminado correctamente.", "OK");
                    else
                        await DisplayAlert("Error", "No existe un usuario con ese código.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error de conexión", ex.Message, "OK");
            }
        }


        // IR A REGISTROPAGE


        private async void Registrar_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new RegistroPage());
        }


        // HASH SHA-256 PARA CONTRASEÑAS


        private string ComputeSha256Hash(string rawData)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }
    }
}
