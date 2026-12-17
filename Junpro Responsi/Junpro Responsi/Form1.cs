using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;

namespace Junpro_Responsi 
{
    //INHERITANCE
    public partial class Form1 : Form
    {
        //ENCAPSULATION
        private readonly string connstring = "Host=localhost;Port=5432;Username=postgres;Password=Informatika;Database=Responsi";
        private string? idTerpilih;
        public Form1()
        {
            InitializeComponent();
            cbStatus.Items.AddRange(new object[] { "Fulltime", "Freelance" })
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbProyek.DropDownStyle = ComboBoxStyle.DropDownList;
            dvgData.ReadOnly = true;
            dvgData.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                cbProyek.DisplayMember = "nama_proyek";
                cbProyek.ValueMember = "id_proyek";
                cbProyek.DataSource = AmbilTabel("SELECT id_proyek, nama_proyek FROM proyek");
                cbProyek.SelectedIndex = -1;
                LoadData();
            }

            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data: " + ex.Message);
            }
        }

        private DataTable AmbilTabel(string sql)
        {
            using var conn = new NpgsqlConnection(connstring);
            conn.Open();
            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            var dt = new DataTable();
            dt.Load(reader);
            return dt;
        }

        private void LoadData()
        {
            DataTable dt = AmbilTabel("SELECT * FROM dev_select()");
            dt.Columns.Add("skor", typeof(decimal));
            dt.Columns.Add("gaji", typeof(decimal));

            foreach (DataRow row in dt.Rows)
            {
                int fitur = Convert.ToInt32(row["_fitur_selesai"]);
                int bug = Convert.ToInt32(row["_jumlah_bug"]);

                //POLYMORPHISM
                Developer dev = row["_status_kontrak"].ToString() == "Fulltime" ? new FulltimeDeveloper(fitur, bug) : new FreelanceDeveloper(fitur, bug);
                row["skor"] = Math.Round(dev.HitungSkor(), 2);
                row["gaji"] = Math.Round(dev.HitungGaji(), 2);

                dvgData.DataScource = dt;
                dvgData.Colums["_id_proyek"].Visible = false;
                dvgData.Colums["gaji"].DefaultCellStyle.Format = "N0";
                dvgData.ClearSelection();
            }
        }

        private bool InputValid(out int fitur, out int bug)
        {
            bool fiturOk = int.TryParse(txtFitur.Text, out fitur);
            bool bugOk = int.TryParse(txtBug.Text, out bug);

            if (string.IsNullOrWhiteSpace(txtNama.Text) || cbStatus.SelectedIndex < 0 || !fiturOk || !bugOk || fitur < 0 || bug < 0)
            {
                MessageBox.Show("Mohon isi semua data. Fitur dan Bug harus berupa angka 0 atau lebih.");
                return false;
            }
            return true;
        }

        private void IsiParameter(NpgsqlCommand cmd, int fitur, int bug)
        {
            cmd.Parameters.AddWithValue("nama_dev", txtNama.Text.Trim());
            cmd.Parameters.AddWithValue("status", cbStatus.Text);
            cmd.Parameters.AddWithValue("fitur", fitur);
            cmd.Parameters.AddWithValue("bug", bug);
            cmd.Parameters.AddWithValue("proyek", cbProyek.SelectedValue!.ToString()!);
        }

        private void Jalankan(NpgsqlCommand cmd, string pesan)
        {
            try
            {
                using var conn = new NpgsqlConnection(connString);
                conn.Open();
                cmd.Connection = conn;

                if ((int)cmd.ExecuteScalar()! == 1)
                {
                    MessageBox.Show(pesan);
                    LoadData();
                    Bersihkan();
                }
                else MessageBox.Show("Data tidak ditemukan.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void Bersihkan()
        {
            txtNama.Clear();
            txtFitur.Clear();
            cbProyek.SelectedIndex = -1;
            cbStatus.SelectedIndex = -1;
            idTerpilih = null;
        }


        private void btnInsert_Click(object sender, EventArgs e)
        {
            if (!InputValid(out int fitur, out int bug)) return;
            using var cmd = new NpgsqlCommand("SELECT dev_insert(@nama_dev, @status, @fitur, @bug, @proyek)",);
            IsiParameter(cmd, fitur, bug);
            Jalankan(cmd, "Data Berhasil ditambahkan");
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (idTerpilih == null)
            {
                MessageBox.Show("Pilih data di tabel dulu.");
                return;
            }

            if (!InputValid(out int fitur, out int bug)) return;

            using var cmd = new NpgsqlCommand("SELECT dev_update(@id, @nama_dev, @status, @fitur, @bug, @proyek)",);
            IsiParameter(cmd, fitur, bug);
            Jalankan(cmd, "Data Berhasil diupdate");
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (idTerpilih == null)
            {
                MessageBox.Show("Pilih data di tabel dulu.");
                return;
            }

            if (MessageBox.Show("Yakin ingin menghapus data ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes) return;

            using var cmd = new NpgsqlCommand("SELECT dev_delete(@id)",);
            cmd.Parameters.AddWithValue("id", idTerpilih);
            Jalankan(cmd, "Data Berhasil dihapus");

        }

        private void dgvData_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dvgData.Rows[e.RowIndex];
            idTerpilih = row.Cells["_id_dev"].Value.ToString();
            txtNama.Text = row.Cells["_nama_dev"].Value.ToString();
            cbProyek.SelectedValue = row.Cells["_id_proyek"].Value.ToString();
            cbStatus.SelectedItem = row.Cells["_status_kontrak"].Value.ToString();
            txtFitur.Text = row.Cells["_fitur_selesai"].Value.ToString();
            txtBug.Text = row.Cells["_jumlah_bug"].Value.ToString();
        }

        public abstract class Developer
        {
            public int Fitur { get; private set; }
            public int Bug { get; private set; }

            protected Developer(int fitur, int bug)
            {
                Fitur = fitur;
                Bug = bug;
            }

            public abstract decimal HitungSkor();
            public abstract decimal HitungGaji();
        }

        public class FreelanceDeveloper : Developer
        {
            public FreelanceDeveloper(int fitur, int bug) : base(fitur, bug) { }
            public override decimal HitungSkor()
            {
                return 100 * (1 - ((Bug * 2m) / (Fitur * 3m)));
            }
            public override decimal HitungGaji()
            {
                decimal skor = HitungSkor();
                if (skor >= 80)
                    return Fitur * 500000;
                else if (skor >= 50)
                    return Fitur * 400000;
                else
                    return Fitur * 250000;
            }
        }

        public class FulltimeDeveloper : Developer
        {
            public FulltimeDeveloper(int fitur, int bug) : base(fitur, bug) { }
            public override decimal HitungSkor()
            {
                return (Fitur * 10m + Bug * 5m);
            }
            public override decimal HitungGaji()
            {
                return 5000000 + HitungSkor() * 20000;
            }
        }
    }
}
