using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Word = Microsoft.Office.Interop.Word;


namespace OrdenamientoMultihilo
{
    public partial class Form1 : Form
    {
        private List<int> listaOriginal;
        private List<int> listaBurbuja;
        private List<int> listaQuick;
        private Thread hiloBurbuja;
        private Stopwatch relojBurbuja = new Stopwatch();
        private Stopwatch relojQuick = new Stopwatch();
        private List<int> listaMerge;
        private List<int> listaSelection;
        private Thread hiloMerge;
        private Thread hiloSelection;
        private Stopwatch relojMerge = new Stopwatch();
        private Stopwatch relojSelection = new Stopwatch();
        private bool cancelar = false;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void btnGenerar_Click(object sender, EventArgs e)
        {
            // para lipiar el chart cada vez que se generan nuevos datos
            chartTiempos.Series.Clear();
            chartTiempos.Titles.Clear();
            chartTiempos.Titles.Add("Comparación de tiempos de ordenamiento");

            int cantidad = (int)numCantidad.Value;
            Random rnd = new Random();
            listaOriginal = new List<int>();
            for (int i = 0; i < cantidad; i++)
                listaOriginal.Add(rnd.Next(0, 1000000));

            MessageBox.Show($"Lista generada correctamente con {cantidad} números.");
        }


        private void btnIniciar_Click(object sender, EventArgs e)
        {
            if (listaOriginal == null || listaOriginal.Count == 0)
            {
                MessageBox.Show("Primero genera los datos.");
                return;
            }

            cancelar = false; // Reinicia la bandera de cancelación

            // Copiar lista original para cada algoritmo
            listaBurbuja = new List<int>(listaOriginal);
            listaQuick = new List<int>(listaOriginal);
            listaMerge = new List<int>(listaOriginal);
            listaSelection = new List<int>(listaOriginal);

            // Reiniciar los progress bar y labels
            progressBurbuja.Value = 0;
            progressQuickSort.Value = 0;
            progressMerge.Value = 0;
            progressSelection.Value = 0;

            lblBurbuja.Text = "Burbuja: 0%";
            lblQuickSort.Text = "QuickSort: 0%";
            lblMerge.Text = "MergeSort: 0%";
            lblSelection.Text = "SelectionSort: 0%";

            // Iniciar hilos
            hiloBurbuja = new Thread(new ThreadStart(OrdenarBurbuja));
            hiloMerge = new Thread(new ThreadStart(OrdenarMerge));
            hiloSelection = new Thread(new ThreadStart(OrdenarSelection));

            hiloBurbuja.Start();
            hiloMerge.Start();
            hiloSelection.Start();

            // Iniciar QuickSort con BackgroundWorker
            backgroundWorkerQuickSort.RunWorkerAsync(listaQuick);
        }
        private void GuardarEnWord(string algoritmo, List<int> lista)
        {
            try
            {
                // Crear instancia de Word
                Word.Application wordApp = new Word.Application();
                Word.Document doc = wordApp.Documents.Add();

                // Agregar título
                Word.Paragraph titulo = doc.Content.Paragraphs.Add();
                titulo.Range.Text = $"Resultado del algoritmo: {algoritmo}";
                titulo.Range.Font.Bold = 1;
                titulo.Range.Font.Size = 14;
                titulo.Range.InsertParagraphAfter();

                // Agregar información adicional
                Word.Paragraph info = doc.Content.Paragraphs.Add();
                info.Range.Text = $"Fecha: {DateTime.Now}\nTotal de elementos: {lista.Count}\n";
                info.Range.InsertParagraphAfter();

                // Agregar los primeros 100 elementos ordenados
                Word.Paragraph datos = doc.Content.Paragraphs.Add();
                datos.Range.Text = "Primeros 100 elementos ordenados:\n";
                datos.Range.InsertParagraphAfter();

                Word.Paragraph contenido = doc.Content.Paragraphs.Add();
                contenido.Range.Text = string.Join(", ", lista.Take(100));
                contenido.Range.InsertParagraphAfter();

                // Guardar archivo
                string ruta = $@"C:\Users\Public\{algoritmo}_Resultado.docx";
                doc.SaveAs2(ruta);
                doc.Close();
                wordApp.Quit();

                MessageBox.Show($"Documento Word creado correctamente:\n{ruta}", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al crear el documento Word:\n{ex.Message}");
            }
        }


        private void OrdenarBurbuja()
        {
            relojBurbuja.Restart();
            int n = listaBurbuja.Count;
            for (int i = 0; i < n - 1; i++)
            {
                for (int j = 0; j < n - i - 1; j++)
                {
                    if (listaBurbuja[j] > listaBurbuja[j + 1])
                    {
                        int temp = listaBurbuja[j];
                        listaBurbuja[j] = listaBurbuja[j + 1];
                        listaBurbuja[j + 1] = temp;
                    }
                }

                if (i % 1000 == 0)
                {
                    int progreso = (int)((i / (float)n) * 100);
                    this.Invoke(new Action(() =>
                    {
                        progressBurbuja.Value = Math.Min(progreso, 100);
                        lblBurbuja.Text = $"Burbuja: {progreso}%";
                    }));
                }
                if (cancelar)
                {
                    this.Invoke(new Action(() =>
                    {
                        lblBurbuja.Text = "Burbuja: Cancelado";
                    }));
                    return;
                }
            }


            relojBurbuja.Stop();
            this.Invoke(new Action(() =>
            {
                progressBurbuja.Value = 100;
                lblBurbuja.Text = $"Burbuja: Completado en {relojBurbuja.ElapsedMilliseconds} ms";
            }));
            GuardarEnWord("Burbuja", listaBurbuja);

        }

        private void QuickSort(List<int> lista, int izquierda, int derecha, BackgroundWorker worker)
        {
            if (cancelar)
                return;

            if (izquierda < derecha)
            {
                int pivot = Particionar(lista, izquierda, derecha);
                QuickSort(lista, izquierda, pivot - 1, worker);
                QuickSort(lista, pivot + 1, derecha, worker);
            }
            if (derecha % 1000 == 0)
            {
                int progreso = (int)((derecha / (float)lista.Count) * 100);
                worker.ReportProgress(Math.Min(progreso, 100));
            }
        }

        private int Particionar(List<int> lista, int izquierda, int derecha)
        {
            int pivote = lista[derecha];
            int i = izquierda - 1;
            for (int j = izquierda; j < derecha; j++)
            {
                if (lista[j] <= pivote)
                {
                    i++;
                    int temp = lista[i];
                    lista[i] = lista[j];
                    lista[j] = temp;
                }
            }
            int temp2 = lista[i + 1];
            lista[i + 1] = lista[derecha];
            lista[derecha] = temp2;
            return i + 1;
        }
        private void backgroundWorkerQuickSort_DoWork(object sender, DoWorkEventArgs e)
        {
            relojQuick.Restart();
            List<int> lista = (List<int>)e.Argument;
            QuickSort(lista, 0, lista.Count - 1, backgroundWorkerQuickSort);
        }

        private void backgroundWorkerQuickSort_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            progressQuickSort.Value = e.ProgressPercentage;
            lblQuickSort.Text = $"QuickSort: {e.ProgressPercentage}%";
        }

        private void backgroundWorkerQuickSort_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            relojQuick.Stop();
            lblQuickSort.Text = $"QuickSort: Completado en {relojQuick.ElapsedMilliseconds} ms";
            progressQuickSort.Value = 100;
            MostrarGraficoTiempos();
            GuardarEnWord("QuickSort", listaQuick);
        }

        private void progressQuickSort_Click(object sender, EventArgs e)
        {

        }
        private void MostrarGraficoTiempos()
        {
            chartTiempos.Series.Clear();
            chartTiempos.ChartAreas[0].AxisX.Title = "Algoritmo";
            chartTiempos.ChartAreas[0].AxisY.Title = "Tiempo (ms)";

            var serie = chartTiempos.Series.Add("Tiempos");
            serie.ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Column;

            serie.Points.AddXY("Burbuja", relojBurbuja.ElapsedMilliseconds);
            serie.Points.AddXY("QuickSort", relojQuick.ElapsedMilliseconds);

            if (relojMerge != null)
                serie.Points.AddXY("MergeSort", relojMerge.ElapsedMilliseconds);
            if (relojSelection != null)
                serie.Points.AddXY("SelectionSort", relojSelection.ElapsedMilliseconds);
        }

        private void btnDetener_Click(object sender, EventArgs e)
        {
            cancelar = true;
            MessageBox.Show("Cancelando procesos...");
        }
        private void OrdenarSelection()
        {
            relojSelection.Restart();
            int n = listaSelection.Count;
            for (int i = 0; i < n - 1; i++)
            {
                int min = i;
                for (int j = i + 1; j < n; j++)
                {
                    if (listaSelection[j] < listaSelection[min])
                        min = j;
                }

                int temp = listaSelection[min];
                listaSelection[min] = listaSelection[i];
                listaSelection[i] = temp;

                if (i % 1000 == 0)
                {
                    int progreso = (int)((i / (float)n) * 100);
                    this.Invoke(new Action(() =>
                    {
                        progressSelection.Value = Math.Min(progreso, 100);
                        lblSelection.Text = $"SelectionSort: {progreso}%";
                    }));
                }

                if (cancelar) return;
            }
            relojSelection.Stop();
            this.Invoke(new Action(() =>
            {
                lblSelection.Text = $"SelectionSort: Completado en {relojSelection.ElapsedMilliseconds} ms";
                progressSelection.Value = 100;
            }));
            GuardarEnWord("SelectionSort", listaSelection);

        }
        private void OrdenarMerge()
        {
            relojMerge.Restart();
            MergeSort(listaMerge, 0, listaMerge.Count - 1);
            relojMerge.Stop();

            this.Invoke(new Action(() =>
            {
                lblMerge.Text = $"MergeSort: Completado en {relojMerge.ElapsedMilliseconds} ms";
                progressMerge.Value = 100;
            }));
            GuardarEnWord("MergeSort", listaMerge);

        }

        private void MergeSort(List<int> lista, int izquierda, int derecha)
        {
            if (izquierda >= derecha || cancelar) return;

            int medio = (izquierda + derecha) / 2;
            MergeSort(lista, izquierda, medio);
            MergeSort(lista, medio + 1, derecha);
            Merge(lista, izquierda, medio, derecha);

            if (derecha % 1000 == 0)
            {
                int progreso = (int)((derecha / (float)lista.Count) * 100);
                this.Invoke(new Action(() =>
                {
                    progressMerge.Value = Math.Min(progreso, 100);
                    lblMerge.Text = $"MergeSort: {progreso}%";
                }));
            }
        }

        private void Merge(List<int> lista, int izquierda, int medio, int derecha)
        {
            int n1 = medio - izquierda + 1;
            int n2 = derecha - medio;

            var izquierdaArr = new int[n1];
            var derechaArr = new int[n2];

            for (int i = 0; i < n1; i++)
                izquierdaArr[i] = lista[izquierda + i];
            for (int j = 0; j < n2; j++)
                derechaArr[j] = lista[medio + 1 + j];

            int i1 = 0, j1 = 0, k = izquierda;
            while (i1 < n1 && j1 < n2)
            {
                if (izquierdaArr[i1] <= derechaArr[j1])
                    lista[k++] = izquierdaArr[i1++];
                else
                    lista[k++] = derechaArr[j1++];
            }
            while (i1 < n1)
                lista[k++] = izquierdaArr[i1++];
            while (j1 < n2)
                lista[k++] = derechaArr[j1++];
        }
        private void GuardarIteracionesEnWord(List<int> lista, string nombreAlgoritmo)
        {
            Word.Application wordApp = new Word.Application();
            Word.Document doc = wordApp.Documents.Add();

            Word.Paragraph titulo = doc.Content.Paragraphs.Add();
            titulo.Range.Text = $"Iteraciones del algoritmo {nombreAlgoritmo}";
            titulo.Range.InsertParagraphAfter();

            int limite = Math.Min(lista.Count, 1000); // Guardar primeras 1000 líneas máximo
            for (int i = 0; i < limite; i++)
            {
                doc.Content.Text += lista[i].ToString() + "\n";
            }

            string ruta = $"C:\\Iteraciones_{nombreAlgoritmo}.docx";
            doc.SaveAs2(ruta);
            doc.Close();
            wordApp.Quit();

            MessageBox.Show($"Archivo guardado en {ruta}");
        }

        private void numCantidad_ValueChanged(object sender, EventArgs e)
        {

        }

        private void chartTiempos_Click(object sender, EventArgs e)
        {

        }
    }
}
