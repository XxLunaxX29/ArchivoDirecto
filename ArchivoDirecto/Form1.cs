using ArchivoDirecto;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace ArchivoDirecto
{
    public partial class Form1 : Form
    {
        private List<string[]> Datas;
        private string[] headers;
        private int selectedRowIndex = -1;
        private string rutaArchivoActual;
        const int TAM_REGISTRO = 60;
        public Form1()
        {
            InitializeComponent();
            ConfigurarDataGridView();

            DgvDATAS.SelectionChanged += DataGridView1_SelectionChanged;
            DgvProperties.Rows.Clear();

        }

        private void ConfigurarDataGridView()
        {

            if (DgvProperties.Columns.Count == 0)
            {
                DgvProperties.Columns.Add("Propiedad", "Propiedad");
                DgvProperties.Columns.Add("Valor", "Valor");
            }

            // Habilitar modo virtual para mejor rendimiento
            DgvDATAS.VirtualMode = true;
            DgvDATAS.ReadOnly = true;
            DgvDATAS.AllowUserToAddRows = false;
            DgvDATAS.AllowUserToDeleteRows = false;

            // Selección por fila completa para facilitar la edición
            DgvDATAS.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            DgvDATAS.MultiSelect = false;

            // Optimizaciones de rendimiento
            DgvDATAS.RowHeadersVisible = false;
            DgvDATAS.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            // Eventos del modo virtual
            DgvDATAS.CellValueNeeded += DataGridView1_CellValueNeeded;

            // Configuración del grid de edición (una sola fila)
            dataGridView2.ReadOnly = false;
            dataGridView2.AllowUserToAddRows = false;
            dataGridView2.AllowUserToDeleteRows = false;
            dataGridView2.RowHeadersVisible = false;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.CellSelect;

            DgvProperties.AllowUserToAddRows = false;
            DgvProperties.AllowUserToDeleteRows = false;
            DgvProperties.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
        string Formatear(string texto, int tamaño)
        {
            if (texto.Length > tamaño)
                return texto.Substring(0, tamaño);
            return texto.PadRight(tamaño, ' ');
        }
        private void CargarArchivo(string rutaArchivo)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                //Leer la primera línea 
                string? firstLine = File.ReadLines(rutaArchivo).FirstOrDefault();

                // Validar si el archivo está vacío
                if (string.IsNullOrEmpty(firstLine))
                {
                    MessageBox.Show("El archivo está vacío.", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                headers = firstLine.Split(',');

                // Leer todas las líneas del CSV
                Datas = File.ReadAllLines(rutaArchivo)
                              .Skip(1) // Saltar encabezado
                              .Select(line => line.Split(','))
                              .ToList();



                DgvDATAS.Columns.Clear();

                for (int i = 0; i < headers.Length; i++)
                {
                    DgvDATAS.Columns.Add($"Column{i}", headers[i]);
                }

                // Establecer número de filas
                DgvDATAS.RowCount = Datas.Count;

                // Preparar grid de edición con las mismas columnas
                dataGridView2.Columns.Clear();
                for (int i = 0; i < headers.Length; i++)
                {
                    dataGridView2.Columns.Add($"EditCol{i}", headers[i]);
                }
                dataGridView2.RowCount = 1; // una fila para editar

                selectedRowIndex = -1;
                DgvDATAS.ClearSelection();

                MessageBox.Show($"Se cargaron {Datas.Count:N0} registros exitosamente.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar el archivo: {ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DataGridView1_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            // Solo proporcionar datos cuando se necesiten (virtualización)
            if (Datas != null && e.RowIndex < Datas.Count)
            {
                var row = Datas[e.RowIndex];
                if (e.ColumnIndex < row.Length)
                {
                    e.Value = row[e.ColumnIndex];
                }
            }
        }

        private void DataGridView1_SelectionChanged(object? sender, EventArgs e)
        {
            if (Datas == null)
            {
                selectedRowIndex = -1;
                return;
            }

            // Guardar edición pendiente de la fila previamente seleccionada
            if (selectedRowIndex >= 0 && selectedRowIndex < Datas.Count)
            {
                SaveEditorToCsvData(selectedRowIndex);
            }

            if (DgvDATAS.SelectedRows.Count == 0)
            {
                selectedRowIndex = -1;
                return;
            }

            var sel = DgvDATAS.SelectedRows[0];
            int rowIndex = sel.Index;
            if (rowIndex < 0 || rowIndex >= Datas.Count)
            {
                selectedRowIndex = -1;
                return;
            }

            selectedRowIndex = rowIndex;
            LoadRowIntoEditor(Datas[rowIndex]);
        }

        private void LoadRowIntoEditor(string[] row)
        {
            // Asegurar columnas coinciden
            int colCount = Math.Min(row.Length, dataGridView2.ColumnCount);

            // Limpiar celdas restantes si hay menos columnas
            for (int i = 0; i < dataGridView2.ColumnCount; i++)
            {
                dataGridView2.Rows[0].Cells[i].Value = i < colCount ? row[i] : string.Empty;
            }
        }

        private void SaveEditorToCsvData(int rowIndex)
        {
            if (Datas == null || headers == null) return;
            if (rowIndex < 0 || rowIndex >= Datas.Count) return;

            // Asegurar que se confirmen los cambios en el DataGridView de edición
            try
            {
                // Finaliza edición en curso y forzar commit
                dataGridView2.EndEdit();
                dataGridView2.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
            catch
            {
                // Ignorar errores de commit; se seguirá intentando guardar valores actuales de celdas
            }

            var newRow = new string[headers.Length];
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = dataGridView2.Rows[0].Cells[i];
                newRow[i] = cell?.Value?.ToString() ?? string.Empty;
            }

            Datas[rowIndex] = newRow;


            // refrescar fila
            DgvDATAS.InvalidateRow(rowIndex);

            // Refrescar fila en el DataGridView virtual
            DgvDATAS.InvalidateRow(rowIndex);
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            BuscarArchivo();
        }
        private void BuscarArchivo()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Archivos CSV|*.csv| Archivos JSON|*.json|Archivo XML|*.xml| Archivos TXT|*.txt";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    rutaArchivoActual = ofd.FileName;
                    CargarArchivo(ofd.FileName);
                }
            }
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (Datas == null || Datas.Count == 0)
            {
                MessageBox.Show("No hay datos para guardar.", "Información",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (string.IsNullOrEmpty(rutaArchivoActual))
            {
                MessageBox.Show("No se ha cargado ningún archivo para guardar.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // Guardar edición actual de la fila seleccionada (si hay)
            if (selectedRowIndex >= 0 && selectedRowIndex < Datas.Count)
            {
                SaveEditorToCsvData(selectedRowIndex);
            }

            try
            {
                Cursor = Cursors.WaitCursor;

                // Construir líneas (primera línea: encabezados)
                var lines = new List<string>
                {
                     string.Join(",", headers)
                };

                // Agregar todas las filas
                lines.AddRange(Datas.Select(r => string.Join(",", r)));

                // Sobrescribir el archivo original
                File.WriteAllLines(rutaArchivoActual, lines);

                MessageBox.Show("Archivo actualizado correctamente.", "Éxito",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al actualizar el archivo: {ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

        }
        private void MostrarPropiedadesArchivo(Propiedades propiedades)
        {
            DgvProperties.Rows.Clear();

            FileInfo info = new FileInfo(propiedades.Ruta);

            // Propiedades del archivo
            string nombre = info.Name;
            string tipo = info.Extension;
            string ubicacion = info.FullName;
            string carpeta = info.DirectoryName;
            string tamano = (info.Length / 1024.0).ToString("F2") + " KB";
            string fechaCreacion = info.CreationTime.ToString();
            string ultimoAcceso = info.LastAccessTime.ToString();
            DgvProperties.Rows.Add("Nombre", nombre);
            DgvProperties.Rows.Add("Tipo", tipo);
            DgvProperties.Rows.Add("Ubicación", ubicacion);
            DgvProperties.Rows.Add("Carpeta contenedora", carpeta);
            DgvProperties.Rows.Add("Tamaño", tamano);

            DgvProperties.Rows.Add("Fecha de creación", fechaCreacion);
            DgvProperties.Rows.Add("Último acceso", ultimoAcceso);

        }
        private void btnPropiedades_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(rutaArchivoActual))
            {
                MessageBox.Show("No hay ningún archivo cargado.");
                return;
            }

            Propiedades propiedades = new Propiedades
            {
                Ruta = rutaArchivoActual
            };

            MostrarPropiedadesArchivo(propiedades);
        }
        private void CopiarArchivo()
        {
            try
            {
                OpenFileDialog openFileDialog1 = new OpenFileDialog();
                openFileDialog1.Filter = "Archivos de texto (*.txt)|*.txt|Archivos CSV (*.csv)|*.csv|Archivos de datos (*.dat)|*.dat|Archivos de datos (*.xml)|*.xml|Todos los archivos (*.*)|*.*";
                openFileDialog1.Title = "Seleccionar archivo a copiar";
                if (openFileDialog1.ShowDialog() == DialogResult.OK)
                {
                    string rutaOrigen = openFileDialog1.FileName;

                    FolderBrowserDialog folderBrowserDialog1 = new FolderBrowserDialog();
                    folderBrowserDialog1.Description = "Seleccione la carpeta de destino";
                    if (folderBrowserDialog1.ShowDialog() == DialogResult.OK)
                    {
                        string carpetaDestino = folderBrowserDialog1.SelectedPath;
                        string nombreArchivo = Path.GetFileName(rutaOrigen);
                        string rutaDestino = Path.Combine(carpetaDestino, nombreArchivo);

                        if (File.Exists(rutaDestino))
                        {
                            DialogResult resultado = MessageBox.Show("El archivo ya existe en la carpeta de destino. ¿Desea reemplazarlo?", "Confirmación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                            if (resultado == DialogResult.No)
                            {
                                return;
                            }
                            File.Delete(rutaDestino);
                        }

                        File.Copy(rutaOrigen, rutaDestino);
                        MessageBox.Show("Archivo copiado exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al copiar el archivo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCopiar_Click(object sender, EventArgs e)
        {
            CopiarArchivo();
        }
        private static bool Eliminar()
        {
            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                string filepath = ofd.FileName;
                DialogResult resultado = MessageBox.Show("¿Desea eliminarlo?", "Confirmación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (resultado == DialogResult.No)
                {
                    return false;
                }

                File.Delete(filepath);
            }

            return true;
        }

        private void brnEliminar_Click(object sender, EventArgs e)
        {
            Eliminar();
        }

        private void MoverArchivo()
        {
            try
            {
                OpenFileDialog openFileDialog1 = new OpenFileDialog();
                openFileDialog1.Filter = "Archivos de texto (*.txt)|*.txt|Archivos CSV (*.csv)|*.csv|Archivos de datos (*.dat)|*.dat|Archivos JSON (*.json)|*.json|Archivos JSON (*.xml)|*.xml|Todos los archivos (*.*)|*.*";
                openFileDialog1.Title = "Seleccionar archivo a mover";
                if (openFileDialog1.ShowDialog() == DialogResult.OK)
                {
                    string rutaOrigen = openFileDialog1.FileName;

                    FolderBrowserDialog folderBrowserDialog1 = new FolderBrowserDialog();
                    folderBrowserDialog1.Description = "Seleccione la carpeta de destino";
                    if (folderBrowserDialog1.ShowDialog() == DialogResult.OK)
                    {
                        string carpetaDestino = folderBrowserDialog1.SelectedPath;
                        string nombreArchivo = Path.GetFileName(rutaOrigen);
                        string rutaDestino = Path.Combine(carpetaDestino, nombreArchivo);

                        if (File.Exists(rutaDestino))
                        {
                            DialogResult resultado = MessageBox.Show("El archivo ya existe en la carpeta de destino. ¿Desea reemplazarlo?", "Confirmación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                            if (resultado == DialogResult.No)
                            {
                                return;
                            }
                            File.Delete(rutaDestino);
                        }

                        File.Move(rutaOrigen, rutaDestino);
                        MessageBox.Show("Archivo movido exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al mover el archivo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMover_Click(object sender, EventArgs e)
        {
            MoverArchivo();
        }

        private void CrearArchivo()
        {
            if (string.IsNullOrWhiteSpace(txtCodigoPostal.Text) || string.IsNullOrWhiteSpace(txtCalle.Text) || string.IsNullOrWhiteSpace(txtDomicilio.Text))
            {
                MessageBox.Show("Debes llenar con informacion.",
                    "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!int.TryParse(txtCodigoPostal.Text, out int clave))
            {
                MessageBox.Show("El código postal debe ser un número.",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (clave < 1 || clave > 1000)
            {
                MessageBox.Show("La clave debe estar entre 0 y 1000.",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }


            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Archivos CSV (*.csv)|*.csv|Archivos de texto (*.txt)|*.txt|Archivo xml (*.xml)|*.xml|Archivo xml (*.json)|*.json|Todos los archivos (*.*)|*.*";
            sfd.Title = "Guardar archivo";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string ruta = sfd.FileName;

                    // Primera línea: encabezado
                    string encabezado = "CodigoPostal,Calle,Domicilio";

                    // Segunda línea: datos
                    string datos = txtCodigoPostal.Text + "," + txtCalle.Text + "," + txtDomicilio.Text;

                    // Escribir ambas líneas
                    File.WriteAllLines(ruta, new string[]
                    {
                encabezado,
                datos
                    });

                    MessageBox.Show("Archivo creado correctamente con encabezados.",
                        "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtCodigoPostal.Clear();
                    txtCalle.Clear();
                    txtDomicilio.Clear();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al crear el archivo: " + ex.Message,
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnCrearArchivo_Click(object sender, EventArgs e)
        {
            CrearArchivo();
        }

        private void btnRenombrar_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Todos los archivos (*.*)|*.*";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                string rutaOriginal = ofd.FileName;
                string carpeta = Path.GetDirectoryName(rutaOriginal);
                string extension = Path.GetExtension(rutaOriginal);

                string nuevoNombre = Microsoft.VisualBasic.Interaction.InputBox(
                    "Ingrese el nuevo nombre del archivo (sin extensión):",
                    "Renombrar archivo");

                if (string.IsNullOrWhiteSpace(nuevoNombre))
                {
                    MessageBox.Show("Nombre no válido.");
                    return;
                }

                string nuevaRuta = Path.Combine(carpeta, nuevoNombre + extension);

                if (File.Exists(nuevaRuta))
                {
                    MessageBox.Show("Ya existe un archivo con ese nombre.");
                    return;
                }

                try
                {
                    File.Move(rutaOriginal, nuevaRuta);
                    MessageBox.Show("Archivo renombrado correctamente.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al renombrar: " + ex.Message);
                }
            }
        }

        private void btnCrearCarpeta_Click(object sender, EventArgs e)
        {
            try
            {
                FolderBrowserDialog fbd = new FolderBrowserDialog();
                fbd.Description = "Seleccione la ubicación donde se creará la carpeta";

                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    string rutaBase = fbd.SelectedPath;

                    string nombreCarpeta = Microsoft.VisualBasic.Interaction.InputBox(
                        "Ingrese el nombre de la nueva carpeta:",
                        "Crear carpeta");

                    if (string.IsNullOrWhiteSpace(nombreCarpeta))
                    {
                        MessageBox.Show("Debe ingresar un nombre válido.",
                            "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string rutaNuevaCarpeta = Path.Combine(rutaBase, nombreCarpeta);

                    if (Directory.Exists(rutaNuevaCarpeta))
                    {
                        MessageBox.Show("La carpeta ya existe.",
                            "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    Directory.CreateDirectory(rutaNuevaCarpeta);

                    MessageBox.Show("Carpeta creada correctamente.",
                        "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear la carpeta: " + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnAgregarInfromacion_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(rutaArchivoActual))
            {
                MessageBox.Show("Primero debes abrir un archivo.");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtCodigoPostal.Text) || string.IsNullOrWhiteSpace(txtCalle.Text) || string.IsNullOrWhiteSpace(txtDomicilio.Text))
            {
                MessageBox.Show("No dejes campos vacíos.");
                return;
            }
            if (!int.TryParse(txtCodigoPostal.Text, out int clave))
            {
                MessageBox.Show("El código postal debe ser un número.");
                return;
            }
            if (clave < 1 || clave > 1000)
            {
                MessageBox.Show("La clave debe estar entre 0 y 1000.");
                return;
            }
            string registro =
                Formatear(txtCodigoPostal.Text, 10) +
                Formatear(txtCalle.Text, 25) +
                Formatear(txtDomicilio.Text, 25);
            byte[] buffer = Encoding.ASCII.GetBytes(registro);
            using (FileStream fs = new FileStream(rutaArchivoActual, FileMode.OpenOrCreate))
            {
                fs.Seek(clave * TAM_REGISTRO, SeekOrigin.Begin);
                fs.Write(buffer, 0, TAM_REGISTRO);
            }
            LeerArchivo();
            MessageBox.Show("Informacion Agregada");
            txtCalle.Clear();
            txtDomicilio.Clear();
            txtCodigoPostal.Clear();
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(rutaArchivoActual))
            {
                MessageBox.Show("Primero abre un archivo.");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtBuscar.Text))
            {
                MessageBox.Show("Inserta la clave a buscar.");
                return;
            }
            if (!int.TryParse(txtBuscar.Text, out int clave))
            {
                MessageBox.Show("La clave debe ser un número");
                return;
            }

            if (clave < 1 || clave > 1000)
            {
                MessageBox.Show("Clave fuera de rango");
                return;
            }
            using (FileStream fs = new FileStream(rutaArchivoActual, FileMode.Open))
            {
                long posicion = clave * TAM_REGISTRO;
                if (posicion >= fs.Length)
                {
                    MessageBox.Show("Clave no encontrada");
                    return;
                }
                fs.Seek(posicion, SeekOrigin.Begin);
                byte[] buffer = new byte[TAM_REGISTRO];
                fs.Read(buffer, 0, TAM_REGISTRO);
                string registro = Encoding.ASCII.GetString(buffer);

                string CodigoPostal = registro.Substring(0, 10).Trim();
                string calle = registro.Substring(10, 25).Trim();
                string domicilio = registro.Substring(35, 25).Trim();

                if (string.IsNullOrWhiteSpace(CodigoPostal))
                {
                    MessageBox.Show("Clave no encontrada");
                    return;
                }

                MessageBox.Show($"Encontrado:\n{CodigoPostal} - {calle} - {domicilio}");
            }
        }

        private void btnEliminarFila_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(rutaArchivoActual))
            {
                MessageBox.Show("Abra un archivo primero.");
                return;
            }

            if (!int.TryParse(txtBuscar.Text, out int clave))
            {
                MessageBox.Show("Ingrese una clave válida.");
                return;
            }

            if (clave < 1 || clave > 1000)
            {
                MessageBox.Show("Clave fuera de rango.");
                return;
            }

            long posicion = (clave - 1) * TAM_REGISTRO + TAM_REGISTRO;

            using (FileStream fs = new FileStream(rutaArchivoActual, FileMode.Open, FileAccess.Write))
            {
                if (posicion >= fs.Length)
                {
                    MessageBox.Show("Registro no encontrado.");
                    return;
                }

                string vacio = new string(' ', TAM_REGISTRO);
                byte[] buffer = Encoding.ASCII.GetBytes(vacio);

                fs.Seek(posicion, SeekOrigin.Begin);
                fs.Write(buffer, 0, TAM_REGISTRO);
            }

            LeerArchivo();
            MessageBox.Show("Registro eliminado correctamente.");
        }
        void LeerArchivo()
        {
            Datas = new List<string[]>();
            DgvDATAS.Rows.Clear();

            using (FileStream fs = new FileStream(rutaArchivoActual, FileMode.OpenOrCreate))
            {
                byte[] buffer = new byte[TAM_REGISTRO];
                fs.Seek(TAM_REGISTRO, SeekOrigin.Begin); // saltar el encabezado
                while (fs.Read(buffer, 0, TAM_REGISTRO) == TAM_REGISTRO)
                {
                    string registro = Encoding.ASCII.GetString(buffer);

                    string CodigoPostal = registro.Substring(0, 10).Trim();
                    string calle = registro.Substring(10, 25).Trim();
                    string domicilio = registro.Substring(35, 25).Trim();

                    if (CodigoPostal != "")
                    {
                        Datas.Add(new string[]
                            { CodigoPostal, calle, domicilio });
                    }
                }
            }
            DgvDATAS.RowCount = Datas.Count;
            DgvDATAS.Refresh();

        }
    }
}
