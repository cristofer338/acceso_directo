using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace acceso_directo
{
    public partial class Form1 : Form
    {
        private const int NAME_LENGTH = 50; // chars
        private readonly int RECORD_SIZE = 4 + NAME_LENGTH * 2 + 4; // Id(int) + Nombre (chars*2) + Edad(int)
        private string filePath = "personas.dat";

        private class Persona
        {
            public int Id { get; set; }
            public string Nombre { get; set; }
            public int Edad { get; set; }
        }

        public Form1()
        {
            InitializeComponent();
            InitializeGrid();

            // Wire up button events
            btnCargar.Click += BtnCargar_Click;
            
            btnModificar.Click += BtnModificar_Click;
            btnEliminar.Click += BtnEliminar_Click;
           
          
        }

        private void InitializeGrid()
        {
            dataGridView1.Columns.Clear();
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.Columns.Add("Id", "Id");
            dataGridView1.Columns.Add("Nombre", "Nombre");
            dataGridView1.Columns.Add("Edad", "Edad");
        }


        void ClearInputs()
        {
            txtId.Text = string.Empty;
            txtNombre.Text = string.Empty;
            txtEdad.Text = string.Empty;
            txtBuscar.Text = string.Empty;
        }
        private Persona BuscarEnGrid(int id)
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;
                if (int.TryParse(row.Cells[0].Value?.ToString(), out int rowId) && rowId == id)
                {
                    return new Persona
                    {
                        Id = rowId,
                        Nombre = row.Cells[1].Value?.ToString() ?? "",
                        Edad = int.TryParse(row.Cells[2].Value?.ToString(), out int edad) ? edad : 0
                    };
                }
            }
            return null;
        }

        private Persona BuscarSecuencial(int id)
        {
            if (!File.Exists(filePath)) return null;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var br = new BinaryReader(fs, Encoding.Unicode))
            {
                long totalRecords = fs.Length / RECORD_SIZE;
                for (long i = 0; i < totalRecords; i++)
                {
                    fs.Seek(i * RECORD_SIZE, SeekOrigin.Begin);
                    int rid = br.ReadInt32();
                    var chars = br.ReadChars(NAME_LENGTH);
                    int edad = br.ReadInt32();

                    if (rid == id)
                    {
                        return new Persona
                        {
                            Id = rid,
                            Nombre = new string(chars).TrimEnd('\0').Trim(),
                            Edad = edad
                        };
                    }
                }
            }
            return null; // no encontrado
        }


        private List<Persona> GetRecordsFromGrid()
        {
            var records = new List<Persona>();
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;
                if (!int.TryParse(row.Cells[0].Value?.ToString(), out int id) || id <= 0) continue;
                string nombre = row.Cells[1].Value?.ToString() ?? string.Empty;
                int edad = 0;
                int.TryParse(row.Cells[2].Value?.ToString(), out edad);
                records.Add(new Persona { Id = id, Nombre = nombre, Edad = edad });
            }
            return records;
        }

        private void BtnCargar_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Archivos DAT|*.dat|Todos los archivos|*.*";
                ofd.Title = "Abrir archivo de personas";

                if (ofd.ShowDialog() != DialogResult.OK) return;

                filePath = ofd.FileName; // actualiza la ruta del archivo actual
                LoadFileToGrid(); // carga los registros en el DataGridView
                MessageBox.Show("Archivo cargado: " + filePath, "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnModificar_Click(object sender, EventArgs e)
        {
            if (!TryReadInputs(out Persona p)) return;
            try
            {
                // Overwrite the record at the Id position
                WriteRecord(p);
                LoadFileToGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ClearInputs();
            }
        }

        private void BtnEliminar_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtId.Text, out int id) || id <= 0)
            {
                MessageBox.Show("Id inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                MarkDeleted(id);
                LoadFileToGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ClearInputs();
            }
        }

      

        private bool TryReadInputs(out Persona p)
        {
            p = null;
            if (!int.TryParse(txtId.Text, out int id) || id <= 0)
            {
                MessageBox.Show("Id inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            var nombre = txtNombre.Text ?? string.Empty;
            if (!int.TryParse(txtEdad.Text, out int edad) || edad < 0)
            {
                MessageBox.Show("Edad inválida.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            p = new Persona { Id = id, Nombre = nombre, Edad = edad };
            return true;
        }

        private void LoadFileToGrid()
        {

            dataGridView1.Rows.Clear();
            if (!File.Exists(filePath)) return;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var br = new BinaryReader(fs, Encoding.Unicode))
            {
                long totalRecords = fs.Length / RECORD_SIZE;

                for (long i = 0; i < totalRecords; i++)
                {
                    fs.Seek(i * RECORD_SIZE, SeekOrigin.Begin);

                    int id = br.ReadInt32();
                    var chars = br.ReadChars(NAME_LENGTH);
                    int edad = br.ReadInt32();

                    if (id != 0)
                    {
                        string nombre = new string(chars).TrimEnd('\0').Trim();
                        dataGridView1.Rows.Add(id, nombre, edad);
                    }
                }
            }
        }

        private void WriteRecord(Persona p)
        {
            if (p.Id <= 0) return;

            long position = (long)(p.Id - 1) * RECORD_SIZE;

            using (var fs = new FileStream(filePath, FileMode.OpenOrCreate, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.Unicode))
            {
                if (fs.Length < position + RECORD_SIZE)
                    fs.SetLength(position + RECORD_SIZE);

                fs.Seek(position, SeekOrigin.Begin);

                bw.Write(p.Id);

                string name = (p.Nombre ?? "").PadRight(NAME_LENGTH, '\0');
                bw.Write(name.ToCharArray());

                bw.Write(p.Edad);
            }
        }

        private Persona ReadRecordAt(int id)
        {
            if (!File.Exists(filePath)) return null;
            long position = (long)(id - 1) * RECORD_SIZE;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            using (var br = new BinaryReader(fs, Encoding.Unicode))
            {
                if (fs.Length < position + RECORD_SIZE) return null; // fuera de rango
                fs.Seek(position, SeekOrigin.Begin);

                int rid = br.ReadInt32();
                if (rid == 0) return null; // registro eliminado

                var chars = br.ReadChars(NAME_LENGTH);
                int edad = br.ReadInt32();

                return new Persona
                {
                    Id = rid,
                    Nombre = new string(chars).TrimEnd('\0').Trim(),
                    Edad = edad
                };
            }
        }

        private void MarkDeleted(int id)
        {
            if (id <= 0 || !File.Exists(filePath)) return;

            long position = (long)(id - 1) * RECORD_SIZE;

            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.Unicode))
            {
                if (fs.Length < position + RECORD_SIZE) return;

                fs.Seek(position, SeekOrigin.Begin);
                bw.Write(0); // id = 0
                bw.Write(new string('\0', NAME_LENGTH).ToCharArray());
                bw.Write(0); // edad = 0
            }
        }

        private void btnBuscar_Click_1(object sender, EventArgs e)
        {
            string texto = txtBuscar.Text.Trim();
            if (!int.TryParse(texto, out int id) || id <= 0)
            {
                MessageBox.Show("Id de búsqueda inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var p = BuscarEnGrid(id) ?? BuscarSecuencial(id); // intenta en grid primero, luego en archivo
            if (p != null)
            {
                txtId.Text = p.Id.ToString();
                txtNombre.Text = p.Nombre;
                txtEdad.Text = p.Edad.ToString();
                MessageBox.Show("Registro encontrado.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Registro no encontrado.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearInputs();
            }
        }

        private void btnGuardar_Click_1(object sender, EventArgs e)
        {
            if (!TryReadInputs(out Persona p)) return;

            // 1️⃣ Agregar al DataGridView
            bool existe = false;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;
                if (row.Cells[0].Value != null && row.Cells[0].Value.ToString() == p.Id.ToString())
                {
                    // Si ya existe, actualizar fila existente
                    row.Cells[1].Value = p.Nombre;
                    row.Cells[2].Value = p.Edad;
                    existe = true;
                    break;
                }
            }
            if (!existe)
            {
                dataGridView1.Rows.Add(p.Id, p.Nombre, p.Edad);
            }

            // 2️⃣ Guardar el DataGridView en el archivo
            var records = GetRecordsFromGrid();
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs, Encoding.Unicode))
            {
                foreach (var r in records)
                {
                    long pos = (long)(r.Id - 1) * RECORD_SIZE;
                    fs.Seek(pos, SeekOrigin.Begin);
                    bw.Write(r.Id);
                    bw.Write((r.Nombre ?? "").PadRight(NAME_LENGTH, '\0').ToCharArray());
                    bw.Write(r.Edad);
                }
            }

            MessageBox.Show("Registro agregado al DataGridView y guardado.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearInputs();
        }

        private void btnGuardarArchivo_Click_1(object sender, EventArgs e)
        {
            // 1️⃣ Pedir al usuario dónde guardar el archivo
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Archivos DAT|*.dat|Todos los archivos|*.*";
                sfd.Title = "Guardar archivo de personas";
                sfd.FileName = "personas.dat";

                if (sfd.ShowDialog() != DialogResult.OK) return;

                string savePath = sfd.FileName;

                // 2️⃣ Obtener registros del DataGridView
                var records = GetRecordsFromGrid();
                if (records.Count == 0)
                {
                    // si no hay registros, crea un archivo vacío
                    using (var fs = File.Create(savePath)) { }
                    MessageBox.Show("Archivo creado vacío: " + savePath, "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // 3️⃣ Guardar con acceso directo
                int maxId = records.Max(r => r.Id);
                using (var fs = new FileStream(savePath, FileMode.OpenOrCreate, FileAccess.Write))
                using (var bw = new BinaryWriter(fs, Encoding.Unicode))
                {
                    fs.SetLength((long)maxId * RECORD_SIZE); // asegurarse de tamaño correcto

                    foreach (var r in records)
                    {
                        long pos = (long)(r.Id - 1) * RECORD_SIZE;// ← acceso directo
                        fs.Seek(pos, SeekOrigin.Begin);

                        bw.Write(r.Id);
                        bw.Write((r.Nombre ?? "").PadRight(NAME_LENGTH, '\0').Substring(0, NAME_LENGTH).ToCharArray());
                        bw.Write(r.Edad);
                    }
                }

                MessageBox.Show("Archivo guardado correctamente en: " + savePath, "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
