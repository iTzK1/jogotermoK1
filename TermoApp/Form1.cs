using System.Data.Common;
using System.Windows.Forms;
using TermoLib;
using static System.Windows.Forms.LinkLabel;
using System.Linq;
using System.Drawing;
using System.Media;
using System.IO;
using System.Drawing.Drawing2D;

namespace TermoApp
{
    public partial class Form1 : Form
    {
        public Termo termo;
        int coluna = 1;

        private int vitorias = 0;
        private int derrotas = 0;
        private Label labelPlacar;
        private Button buttonReiniciarPlacar; // Botão de reiniciar

        // Paleta parecida com o TERMO original
        private readonly Color BoardDefault = Color.White;
        private readonly Color BoardFeedbackGreen = Color.FromArgb(83, 141, 78);
        private readonly Color BoardFeedbackYellow = Color.FromArgb(181, 159, 59);
        private readonly Color BoardFeedbackGray = Color.FromArgb(58, 58, 60);
        private readonly Color KeyboardDefault = SystemColors.Control;

        // Sound players
        private SoundPlayer clickPlayer;
        private SoundPlayer confirmPlayer;
        private SoundPlayer victoryPlayer;
        private SoundPlayer defeatPlayer;

        public Form1()
        {
            termo = new Termo();
            InitializeComponent();
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;

            // Placar
            labelPlacar = new Label();
            labelPlacar.Name = "labelPlacar";
            labelPlacar.Location = new Point(10, 10);
            labelPlacar.Size = new Size(260, 20);
            labelPlacar.Text = $"Vitórias: {vitorias}  Derrotas: {derrotas}";
            this.Controls.Add(labelPlacar);

            // Botão reiniciar placar
            buttonReiniciarPlacar = new Button();
            buttonReiniciarPlacar.Name = "buttonReiniciarPlacar";
            buttonReiniciarPlacar.Text = "Reiniciar Placar";
            buttonReiniciarPlacar.Location = new Point(280, 8);
            buttonReiniciarPlacar.Size = new Size(120, 26);
            buttonReiniciarPlacar.Click += ButtonReiniciarPlacar_Click;
            this.Controls.Add(buttonReiniciarPlacar);

            // Ajustes visuais iniciais
            StyleAllButtons();
            ApplyDefaultPalette();

            // Carrega sons (procura na pasta "sounds" ao lado do exe)
            LoadSounds();

            // Substitui groupboxes por panels para remover borda
            if (groupBox1 != null) ReplaceGroupBoxWithPanel(groupBox1);
            if (groupBox2 != null) ReplaceGroupBoxWithPanel(groupBox2);
        }

        private void LoadSounds()
        {
            try
            {
                string soundsDir = Path.Combine(Application.StartupPath, "sounds");
                clickPlayer = LoadSound(Path.Combine(soundsDir, "click.wav"));
                confirmPlayer = LoadSound(Path.Combine(soundsDir, "confirm.wav"));
                victoryPlayer = LoadSound(Path.Combine(soundsDir, "victory.wav"));
                defeatPlayer = LoadSound(Path.Combine(soundsDir, "defeat.wav"));
            }
            catch
            {
                // Falha ao carregar sons não impede o jogo
            }
        }

        private SoundPlayer LoadSound(string path)
        {
            if (File.Exists(path))
            {
                try
                {
                    var sp = new SoundPlayer(path);
                    return sp;
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        private void PlaySound(SoundPlayer sp, SystemSound fallback = null)
        {
            try
            {
                if (sp != null)
                {
                    sp.Play();
                    return;
                }
            }
            catch
            {
                // ignore and fallback
            }

            // fallback if wav missing or failed
            (fallback ?? SystemSounds.Beep).Play();
        }

        private void ButtonReiniciarPlacar_Click(object sender, EventArgs e)
        {
            vitorias = 0;
            derrotas = 0;
            AtualizaPlacar();
        }

        private void buttonTeclado_Click(object sender, EventArgs e)
        {
            if (coluna > 5) return;
            var button = (Button)sender;
            var linha = termo.palavraAtual;
            var nomeButton = $"button{linha}{coluna}";
            var encontrados = Controls.Find(nomeButton, true);
            if (encontrados == null || encontrados.Length == 0) return;
            var buttonTabuleiro = (Button)encontrados[0];
            buttonTabuleiro.Text = button.Text;
            coluna++;
            PlaySound(clickPlayer, SystemSounds.Beep); // clique virtual
        }

        private void buttonEnter_Click(object sender, EventArgs e)
        {
            var palavra = string.Empty;
            for (int i = 1; i <= 5; i++)
            {
                var botao = RetornaBotao(termo.palavraAtual, i);
                if (botao == null)
                {
                    MessageBox.Show("Linha do tabuleiro incompleta ou botão não encontrado.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                palavra += botao.Text;
            }

            if (string.IsNullOrWhiteSpace(palavra) || palavra.Length < 5)
            {
                MessageBox.Show("Digite 5 letras antes de confirmar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            PlaySound(confirmPlayer, SystemSounds.Asterisk);

            termo.ChecaPalavra(palavra);
            AtualizaTabuleiro();
            AtualizaTeclado();
            coluna = 1;

            var ultimaLinha = termo.tabuleiro.Last();
            bool ganhou = ultimaLinha.All(l => l.cor == 'V');
            bool acabouTentativas = termo.palavraAtual > 6;

            if (ganhou)
            {
                PlaySound(victoryPlayer, SystemSounds.Exclamation);
                vitorias++;
                MessageBox.Show("Parabéns — você acertou!");
            }
            else if (acabouTentativas)
            {
                PlaySound(defeatPlayer, SystemSounds.Hand);
                derrotas++;
                MessageBox.Show($"Fim de jogo — a palavra era: {termo.palavraSorteada}");
            }

            AtualizaProgresso();

            if (ganhou || acabouTentativas)
            {
                ReiniciaRodada();
            }
        }

        private void AtualizaTabuleiro()
        {
            if (termo.tabuleiro == null || termo.tabuleiro.Count == 0) return;
            int ultimaIndex = termo.tabuleiro.Count - 1;
            for (int col = 1; col <= 5; col++)
            {
                var letra = termo.tabuleiro[ultimaIndex][col - 1];
                var botao = RetornaBotao(ultimaIndex + 1, col);
                if (botao == null) continue;

                switch (letra.cor)
                {
                    case 'V':
                        botao.BackColor = BoardFeedbackGreen;
                        botao.ForeColor = Color.White;
                        break;
                    case 'A':
                        botao.BackColor = BoardFeedbackYellow;
                        botao.ForeColor = Color.White;
                        break;
                    case 'P':
                        botao.BackColor = BoardFeedbackGray;
                        botao.ForeColor = Color.White;
                        break;
                    default:
                        botao.BackColor = BoardDefault;
                        botao.ForeColor = Color.Black;
                        break;
                }

                // force repaint (custom paint)
                botao.Invalidate();
            }
        }

        private void AtualizaTeclado()
        {
            if (termo?.teclado == null) return;

            foreach (var par in termo.teclado)
            {
                char letra = par.Key;
                char cor = par.Value;

                foreach (Control ctrl in groupBox2?.Parent?.Controls ?? this.Controls)
                {
                    // now groupBox2 was replaced by a panel named panel_groupBox2 (if replaced),
                    // we search in panel controls by name "groupBox2" child mapping: keep original groupBox2.Controls moved to panel
                }
            }

            // simpler: iterate actual visual keyboard buttons by name prefix (if you set them in Designer)
            if (groupBox2 != null)
            {
                foreach (Control ctrl in groupBox2.Controls)
                {
                    if (ctrl is Button btn && btn.Text.Length == 1)
                    {
                        char letra = btn.Text.ToUpper()[0];
                        if (termo.teclado.TryGetValue(letra, out char cor))
                        {
                            btn.Paint -= Botao_MetadeVerdeMetadeAmarela_Paint;
                            int ocorrencias = termo.palavraSorteada.Count(c => char.ToUpper(c) == letra);

                            if (ocorrencias >= 2 && cor == 'A')
                            {
                                btn.Paint += Botao_MetadeVerdeMetadeAmarela_Paint;
                                btn.Invalidate();
                            }
                            else
                            {
                                switch (cor)
                                {
                                    case 'V':
                                        btn.BackColor = BoardFeedbackGreen;
                                        btn.ForeColor = Color.White;
                                        break;
                                    case 'A':
                                        btn.BackColor = BoardFeedbackYellow;
                                        btn.ForeColor = Color.White;
                                        break;
                                    case 'P':
                                        btn.BackColor = BoardFeedbackGray;
                                        btn.ForeColor = Color.White;
                                        break;
                                    default:
                                        btn.BackColor = KeyboardDefault;
                                        btn.ForeColor = Color.Black;
                                        break;
                                }
                            }
                        }
                    }
                }
            }
        }

        // Paint handler para metade verde/metade amarela no teclado
        private void Botao_MetadeVerdeMetadeAmarela_Paint(object sender, PaintEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            using (Brush verde = new SolidBrush(BoardFeedbackGreen))
            using (Brush amarelo = new SolidBrush(BoardFeedbackYellow))
            {
                var rect = btn.ClientRectangle;
                var metade = new Rectangle(rect.Left, rect.Top, rect.Width / 2, rect.Height);
                var outraMetade = new Rectangle(rect.Left + rect.Width / 2, rect.Top, rect.Width - rect.Width / 2, rect.Height);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillRectangle(verde, metade);
                e.Graphics.FillRectangle(amarelo, outraMetade);

                TextRenderer.DrawText(
                    e.Graphics,
                    btn.Text,
                    btn.Font,
                    rect,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                );
            }
        }

        private Button RetornaBotao(int linha, int coluna)
        {
            var nomeButton = $"button{linha}{coluna}";
            var encontrados = Controls.Find(nomeButton, true);
            if (encontrados == null || encontrados.Length == 0) return null;
            return (Button)encontrados[0];
        }

        private void button85_Click(object sender, EventArgs e)
        {
            if (coluna <= 1) return;

            coluna--;

            var botao = RetornaBotao(termo.palavraAtual, coluna);
            if (botao != null)
            {
                botao.Text = string.Empty;
                PlaySound(clickPlayer, SystemSounds.Beep); // som de apagar
                botao.Invalidate();
            }
        }

        private void InsereLetra(char c)
        {
            if (coluna > 5) return;
            var nomeButton = $"button{termo.palavraAtual}{coluna}";
            var encontrados = Controls.Find(nomeButton, true);
            if (encontrados == null || encontrados.Length == 0) return;
            var botaoTabuleiro = (Button)encontrados[0];
            botaoTabuleiro.Text = c.ToString();
            coluna++;
            PlaySound(clickPlayer, SystemSounds.Beep);
            botaoTabuleiro.Invalidate();
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                buttonEnter_Click(this, EventArgs.Empty);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Back)
            {
                button85_Click(this, EventArgs.Empty);
                e.Handled = true;
                return;
            }

            if (e.KeyCode >= Keys.A && e.KeyCode <= Keys.Z)
            {
                char c = (char)('A' + ((int)e.KeyCode - (int)Keys.A));
                InsereLetra(c);
                e.Handled = true;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                buttonEnter_Click(this, EventArgs.Empty);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Limpa visual do tabuleiro e restaura cores base
        private void LimpaTabuleiro()
        {
            for (int linha = 1; linha <= 6; linha++)
            {
                for (int col = 1; col <= 5; col++)
                {
                    var botao = RetornaBotao(linha, col);
                    if (botao == null) continue;
                    botao.Text = "";
                    botao.BackColor = BoardDefault;
                    botao.ForeColor = Color.Black;
                    botao.Paint -= Botao_MetadeVerdeMetadeAmarela_Paint;
                    botao.Invalidate();
                }
            }

            // Resetar teclado visual
            if (groupBox2 != null)
            {
                foreach (Control ctrl in groupBox2.Controls)
                {
                    if (ctrl is Button kb)
                    {
                        kb.BackColor = KeyboardDefault;
                        kb.ForeColor = Color.Black;
                        kb.Paint -= Botao_MetadeVerdeMetadeAmarela_Paint;
                        kb.Invalidate();
                    }
                }
            }
        }

        private void ReiniciaRodada()
        {
            termo.SorteiaPalavra();
            termo.palavraAtual = 1;
            termo.tabuleiro.Clear();

            var keys = termo.teclado.Keys.ToList();
            foreach (var k in keys)
            {
                termo.teclado[k] = 'C';
            }

            LimpaTabuleiro();
            AtualizaTeclado();
            coluna = 1;
            AtualizaProgresso();
        }

        // Adicione este método à sua classe Form1
        private void ApplyDefaultPalette()
        {
            LimpaTabuleiro();
            AtualizaTeclado();
        }

        // Aplica estilos básicos para ficar parecido com o Termo e mais atraente
        private void StyleAllButtons()
        {
            var boardFont = new Font("Segoe UI", 18F, FontStyle.Bold, GraphicsUnit.Point);
            var kbFont = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);

            for (int linha = 1; linha <= 6; linha++)
            {
                for (int col = 1; col <= 5; col++)
                {
                    var btn = RetornaBotao(linha, col);
                    if (btn == null) continue;

                    ApplyButtonStyle(btn, isBoard: true, boardFont, 10);
                }
            }

            if (groupBox2 != null)
            {
                foreach (Control ctrl in groupBox2.Controls)
                {
                    if (ctrl is Button kb)
                    {
                        ApplyButtonStyle(kb, isBoard: false, kbFont, 8);
                    }
                }
            }

            // Estilizar botão de reiniciar placar também
            if (buttonReiniciarPlacar != null)
            {
                var smallFont = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
                ApplyButtonStyle(buttonReiniciarPlacar, isBoard: false, smallFont, 6);
            }
        }

        // Estiliza um botão: arredonda via Paint (não altera Region), define fontes, hover/press, cursor
        private void ApplyButtonStyle(Button btn, bool isBoard, Font font, int radius)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Font = font;
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Cursor = Cursors.Hand;
            btn.Padding = isBoard ? new Padding(0) : new Padding(6, 3, 6, 3);
            btn.AutoSize = false;

            // Remove handlers duplicates
            btn.Paint -= DrawRoundedButton_Paint;
            btn.MouseEnter -= Btn_MouseEnter;
            btn.MouseLeave -= Btn_MouseLeave;
            btn.MouseDown -= Btn_MouseDown;
            btn.MouseUp -= Btn_MouseUp;

            // Attach new handlers
            btn.Paint += DrawRoundedButton_Paint;
            btn.MouseEnter += Btn_MouseEnter;
            btn.MouseLeave += Btn_MouseLeave;
            btn.MouseDown += Btn_MouseDown;
            btn.MouseUp += Btn_MouseUp;
        }

        // Paint custom que desenha botão com cantos arredondados sem alterar Region (assim texto não é cortado)
        private void DrawRoundedButton_Paint(object sender, PaintEventArgs e)
        {
            var btn = sender as Button;
            if (btn == null) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = btn.ClientRectangle;
            rect.Inflate(-1, -1);

            int radius = 10;
            if (btn.Font.Size < 12) radius = 6;
            using (var path = RoundedRectPath(rect, radius))
            {
                // fill
                using (var brush = new SolidBrush(btn.BackColor))
                {
                    e.Graphics.FillPath(brush, path);
                }

                // optional subtle inner shadow / border
                using (var pen = new Pen(Color.FromArgb(60, Color.Black)))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            // draw text centered
            TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font, btn.ClientRectangle, btn.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private GraphicsPath RoundedRectPath(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.StartFigure();
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void Btn_MouseEnter(object sender, System.EventArgs e)
        {
            if (sender is Button btn && IsDefaultColored(btn))
            {
                btn.BackColor = ChangeBrightness(btn.BackColor, 0.95f);
                btn.Invalidate();
            }
        }

        private void Btn_MouseLeave(object sender, System.EventArgs e)
        {
            if (sender is Button btn && IsDefaultColored(btn))
            {
                if (IsBoardButton(btn)) btn.BackColor = BoardDefault; else btn.BackColor = KeyboardDefault;
                btn.Invalidate();
            }
        }

        private void Btn_MouseDown(object sender, MouseEventArgs e)
        {
            if (sender is Button btn && IsDefaultColored(btn))
            {
                btn.BackColor = ChangeBrightness(btn.BackColor, 0.85f);
                btn.Invalidate();
            }
        }

        private void Btn_MouseUp(object sender, MouseEventArgs e)
        {
            if (sender is Button btn && IsDefaultColored(btn))
            {
                btn.BackColor = ChangeBrightness(btn.BackColor, 1.05f);
                btn.Invalidate();
            }
        }

        private bool IsBoardButton(Button btn)
        {
            if (groupBox1 != null && groupBox1.Controls.Contains(btn)) return true;
            return btn.Font.Size >= 16;
        }

        private bool IsDefaultColored(Button btn)
        {
            var c = btn.BackColor;
            if (c.ToArgb() == BoardFeedbackGreen.ToArgb()) return false;
            if (c.ToArgb() == BoardFeedbackYellow.ToArgb()) return false;
            if (c.ToArgb() == BoardFeedbackGray.ToArgb()) return false;
            return true;
        }

        private Color ChangeBrightness(Color color, float factor)
        {
            int r = (int)Math.Max(0, Math.Min(255, color.R * factor));
            int g = (int)Math.Max(0, Math.Min(255, color.G * factor));
            int b = (int)Math.Max(0, Math.Min(255, color.B * factor));
            return Color.FromArgb(r, g, b);
        }

        // Substitui um GroupBox por um Panel para eliminar borda sem perder filhos
        private void ReplaceGroupBoxWithPanel(GroupBox gb)
        {
            if (gb == null) return;
            var parent = gb.Parent;
            if (parent == null) return;

            var panel = new Panel
            {
                Name = "panel_" + gb.Name,
                Location = gb.Location,
                Size = gb.Size,
                BackColor = gb.BackColor,
                Anchor = gb.Anchor
            };

            // Move children
            var children = gb.Controls.Cast<Control>().ToArray();
            foreach (var child in children)
            {
                gb.Controls.Remove(child);
                // adjust location relative to gb -> relative to same location in panel (same coords)
                panel.Controls.Add(child);
            }

            // Insert panel at same position in parent's control collection
            int idx = parent.Controls.GetChildIndex(gb);
            parent.Controls.Add(panel);
            parent.Controls.SetChildIndex(panel, idx);

            // Create a title label to mimic GroupBox.Text
            if (!string.IsNullOrEmpty(gb.Text))
            {
                var lbl = new Label
                {
                    AutoSize = false,
                    Text = gb.Text,
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold, GraphicsUnit.Point),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = gb.ForeColor,
                    BackColor = parent.BackColor,
                    Size = new Size(gb.Width, 30),
                    Location = new Point(gb.Left, gb.Top - 30)
                };
                parent.Controls.Add(lbl);
                parent.Controls.SetChildIndex(lbl, idx); // place above panel
            }

            // hide original groupbox to keep designer variable (avoid NullRef)
            gb.Visible = false;
        }

        private void AtualizaPlacar()
        {
            labelPlacar.Text = $"Vitórias: {vitorias}  Derrotas: {derrotas}";
        }

        private void AtualizaProgresso()
        {
            int maxTentativas = 6;
            int tentativaAtual = termo.palavraAtual > maxTentativas ? maxTentativas : termo.palavraAtual;
            labelPlacar.Text = $"Tentativa: {tentativaAtual} / {maxTentativas}    Vitórias: {vitorias}  Derrotas: {derrotas}";
        }
    }
}
