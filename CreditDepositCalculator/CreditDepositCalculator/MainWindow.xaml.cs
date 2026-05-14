using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using Microsoft.Win32;

namespace CreditDepositCalculator
{
    // Модель рядка графіку кредиту
    public class CreditScheduleRow
    {
        public int Month { get; set; }
        public string Payment { get; set; } = "";
        public string Principal { get; set; } = "";
        public string Interest { get; set; } = "";
        public string Balance { get; set; } = "";
    }

    // Модель рядка графіку депозиту
    public class DepositScheduleRow
    {
        public int Period { get; set; }
        public string BalanceStart { get; set; } = "";
        public string Interest { get; set; } = "";
        public string Payout { get; set; } = "";
        public string BalanceEnd { get; set; } = "";
    }

    // Збереження результатів для запису у файл
    public class CreditResult
    {
        public double Amount;
        public double Rate;
        public int Term;
        public string PaymentType = "";
        public double TotalPayment;
        public double Overpay;
        public List<CreditScheduleRow> Schedule = new();
    }

    public class DepositResult
    {
        public double Amount;
        public double Rate;
        public int Term;
        public string CompoundType = "";
        public bool Capitalize;
        public double TotalInterest;
        public double FinalAmount;
        public double EffectiveRate;
        public double MonthlyIncome;
        public List<DepositScheduleRow> Schedule = new();
    }

    public partial class MainWindow : Window
    {
        private CreditResult? _lastCreditResult;
        private DepositResult? _lastDepositResult;

        public MainWindow()
        {
            try
            {
                InitializeComponent();
            }
            catch (System.Exception ex)
            {
                // Show detailed error to help identify missing StaticResource
                MessageBox.Show(ex.ToString(), "XAML load error", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }

            // Defer initial selection until Loaded to ensure all named elements
            // are assigned by generated InitializeComponent code.
            this.Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            this.Loaded -= MainWindow_Loaded;
            try
            {
                rbCredit.IsChecked = true;
            }
            catch
            {
                // ignore if controls are not ready; TabChanged has guards
            }
        }

        // Temporary diagnostics to trace initialization order and null refs
        private void LogElementStates(string prefix)
        {
            Debug.WriteLine($"[{prefix}] rbCredit={(rbCredit==null?"null":"ok")}, pnlCreditForm={(pnlCreditForm==null?"null":"ok")}, pnlDepositForm={(pnlDepositForm==null?"null":"ok")}, pnlCreditResults={(pnlCreditResults==null?"null":"ok")}, pnlDepositResults={(pnlDepositResults==null?"null":"ok")}, pnlEmpty={(pnlEmpty==null?"null":"ok")}");
        }

        // Перемикання між вкладками
        private void TabChanged(object sender, RoutedEventArgs e)
        {
            // Diagnostics
            LogElementStates("TabChanged-enter");

            // Guard against Checked firing during InitializeComponent when some
            // named elements may not yet be assigned.
            if (rbCredit == null || pnlCreditForm == null || pnlDepositForm == null
                || pnlCreditResults == null || pnlDepositResults == null || pnlEmpty == null)
            {
                Debug.WriteLine("TabChanged: one or more elements are null — returning early.");
                return;
            }

            bool isCredit = rbCredit.IsChecked == true;

            pnlCreditForm.Visibility = isCredit ? Visibility.Visible : Visibility.Collapsed;
            pnlDepositForm.Visibility = isCredit ? Visibility.Collapsed : Visibility.Visible;

            pnlCreditResults.Visibility = Visibility.Collapsed;
            pnlDepositResults.Visibility = Visibility.Collapsed;
            pnlEmpty.Visibility = Visibility.Visible;
        }

        // ======================== РОЗРАХУНОК КРЕДИТУ ========================

        private void CalculateCredit_Click(object sender, RoutedEventArgs e)
        {
            // Валідація вводу
            if (!TryParseInputDouble(txtCreditAmount.Text, out double amount) || amount <= 0)
            {
                ShowError("Введіть коректну суму кредиту (число більше 0).");
                return;
            }

            if (!TryParseInputDouble(txtCreditRate.Text, out double rate) || rate <= 0 || rate > 200)
            {
                ShowError("Введіть коректну відсоткову ставку (від 0.1 до 200).");
                return;
            }

            if (!int.TryParse(txtCreditTerm.Text, out int term) || term <= 0 || term > 360)
            {
                ShowError("Введіть коректний термін кредиту (від 1 до 360 місяців).");
                return;
            }

            bool isAnnuity = cbCreditType.SelectedIndex == 0;
            double monthlyRate = rate / 100.0 / 12.0;

            var schedule = new List<CreditScheduleRow>();
            double balance = amount;

            if (isAnnuity)
            {
                // Ануїтетний платіж
                double payment = amount * monthlyRate * Math.Pow(1 + monthlyRate, term)
                                 / (Math.Pow(1 + monthlyRate, term) - 1);

                for (int i = 1; i <= term; i++)
                {
                    double interest = balance * monthlyRate;
                    double principal = payment - interest;
                    balance -= principal;
                    if (balance < 0.005) balance = 0;

                    schedule.Add(new CreditScheduleRow
                    {
                        Month = i,
                        Payment = FormatMoney(payment),
                        Principal = FormatMoney(principal),
                        Interest = FormatMoney(interest),
                        Balance = FormatMoney(balance)
                    });
                }
            }
            else
            {
                // Диференційований платіж
                double principalPart = amount / term;

                for (int i = 1; i <= term; i++)
                {
                    double interest = balance * monthlyRate;
                    double payment = principalPart + interest;
                    balance -= principalPart;
                    if (balance < 0.005) balance = 0;

                    schedule.Add(new CreditScheduleRow
                    {
                        Month = i,
                        Payment = FormatMoney(payment),
                        Principal = FormatMoney(principalPart),
                        Interest = FormatMoney(interest),
                        Balance = FormatMoney(balance)
                    });
                }
            }

            // Підрахунок підсумків
            double totalPayment = 0;
            foreach (var row in schedule)
                totalPayment += ParseMoney(row.Payment);

            double overpay = totalPayment - amount;

            // Збереження результату
            _lastCreditResult = new CreditResult
            {
                Amount = amount,
                Rate = rate,
                Term = term,
                PaymentType = isAnnuity ? "Ануїтетний" : "Диференційований",
                TotalPayment = totalPayment,
                Overpay = overpay,
                Schedule = schedule
            };

            // Виведення результатів
            txtResCreditAmount.Text = FormatMoney(amount);
            txtResOverpay.Text = FormatMoney(overpay);
            txtResTotalPay.Text = FormatMoney(totalPayment);
            txtResFirstPayment.Text = schedule.Count > 0 ? schedule[0].Payment : "-";
            txtResLastPayment.Text = schedule.Count > 0 ? schedule[^1].Payment : "-";

            lvCreditSchedule.ItemsSource = schedule;

            // Показати результати
            pnlEmpty.Visibility = Visibility.Collapsed;
            pnlDepositResults.Visibility = Visibility.Collapsed;
            pnlCreditResults.Visibility = Visibility.Visible;
        }

        // ======================== РОЗРАХУНОК ДЕПОЗИТУ ========================

        private void CalculateDeposit_Click(object sender, RoutedEventArgs e)
        {
            if (!TryParseInputDouble(txtDepositAmount.Text, out double amount) || amount <= 0)
            {
                ShowError("Введіть коректну суму депозиту (число більше 0).");
                return;
            }

            if (!TryParseInputDouble(txtDepositRate.Text, out double rate) || rate <= 0 || rate > 200)
            {
                ShowError("Введіть коректну відсоткову ставку (від 0.1 до 200).");
                return;
            }

            if (!int.TryParse(txtDepositTerm.Text, out int term) || term <= 0 || term > 240)
            {
                ShowError("Введіть коректний термін депозиту (від 1 до 240 місяців).");
                return;
            }

            // Визначення кількості місяців між нарахуваннями
            int[] periodMonthsMap = { 1, 3, 12, term };
            int periodMonths = periodMonthsMap[cbDepositCompound.SelectedIndex];
            string[] compoundNames = { "Щомісяця", "Щоквартально", "Щорічно", "В кінці терміну" };
            string compoundName = compoundNames[cbDepositCompound.SelectedIndex];

            bool capitalize = cbCapitalization.SelectedIndex == 0;

            var schedule = new List<DepositScheduleRow>();
            double balance = amount;
            double totalInterest = 0;
            int period = 1;

            for (int m = periodMonths; m <= term; m += periodMonths)
            {
                int actualMonths = Math.Min(periodMonths, term - (m - periodMonths));
                double interest = balance * (rate / 100.0 / 12.0) * actualMonths;
                totalInterest += interest;

                double balStart = balance;
                string payoutStr;

                if (capitalize)
                {
                    balance += interest;
                    payoutStr = "реінвестовано";
                }
                else
                {
                    payoutStr = FormatMoney(interest);
                    // баланс не змінюється
                }

                schedule.Add(new DepositScheduleRow
                {
                    Period = period++,
                    BalanceStart = FormatMoney(balStart),
                    Interest = FormatMoney(interest),
                    Payout = payoutStr,
                    BalanceEnd = FormatMoney(capitalize ? balance : amount)
                });
            }

            double finalAmount = capitalize ? balance : amount + totalInterest;
            double effectiveRate = (Math.Pow(finalAmount / amount, 12.0 / term) - 1) * 100;
            double monthlyIncome = totalInterest / term;

            _lastDepositResult = new DepositResult
            {
                Amount = amount,
                Rate = rate,
                Term = term,
                CompoundType = compoundName,
                Capitalize = capitalize,
                TotalInterest = totalInterest,
                FinalAmount = finalAmount,
                EffectiveRate = effectiveRate,
                MonthlyIncome = monthlyIncome,
                Schedule = schedule
            };

            // Виведення результатів
            txtResDepositAmount.Text = FormatMoney(amount);
            txtResDepositInterest.Text = FormatMoney(totalInterest);
            txtResDepositTotal.Text = FormatMoney(finalAmount);
            txtResEffRate.Text = $"{effectiveRate:F2}%";
            txtResMonthlyIncome.Text = FormatMoney(monthlyIncome);

            lvDepositSchedule.ItemsSource = schedule;

            pnlEmpty.Visibility = Visibility.Collapsed;
            pnlCreditResults.Visibility = Visibility.Collapsed;
            pnlDepositResults.Visibility = Visibility.Visible;
        }

        // ======================== ЗБЕРЕЖЕННЯ У ФАЙЛ ========================

        private void SaveCredit_Click(object sender, RoutedEventArgs e)
        {
            if (_lastCreditResult == null)
            {
                ShowError("Спочатку виконайте розрахунок кредиту.");
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Зберегти результати кредиту",
                Filter = "Текстовий файл (*.txt)|*.txt|Усі файли (*.*)|*.*",
                FileName = "credit_result.txt"
            };

            if (dlg.ShowDialog() == true)
            {
                var d = _lastCreditResult;
                var sb = new StringBuilder();
                sb.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"Amount: {d.Amount:N2}");
                sb.AppendLine($"Rate: {d.Rate}%");
                sb.AppendLine($"TermMonths: {d.Term}");
                sb.AppendLine($"PaymentType: {d.PaymentType}");
                sb.AppendLine($"TotalPayment: {d.TotalPayment:N2}");
                sb.AppendLine($"Overpay: {d.Overpay:N2}");
                sb.AppendLine();
                sb.AppendLine("Schedule:");
                sb.AppendLine("Month;Payment;Principal;Interest;Balance");
                foreach (var row in d.Schedule)
                {
                    // remove currency suffix and spaces from formatted values
                    sb.AppendLine($"{row.Month};{row.Payment};{row.Principal};{row.Interest};{row.Balance}");
                }

                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show($"Файл успішно збережено:\n{dlg.FileName}", "Збережено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SaveDeposit_Click(object sender, RoutedEventArgs e)
        {
            if (_lastDepositResult == null)
            {
                ShowError("Спочатку виконайте розрахунок депозиту.");
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = "Зберегти результати депозиту",
                Filter = "Текстовий файл (*.txt)|*.txt|Усі файли (*.*)|*.*",
                FileName = "deposit_result.txt"
            };

            if (dlg.ShowDialog() == true)
            {
                var d = _lastDepositResult;
                var sb = new StringBuilder();
                sb.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"Amount: {d.Amount:N2}");
                sb.AppendLine($"Rate: {d.Rate}%");
                sb.AppendLine($"TermMonths: {d.Term}");
                sb.AppendLine($"CompoundType: {d.CompoundType}");
                sb.AppendLine($"Capitalize: {(d.Capitalize ? "Yes" : "No")}");
                sb.AppendLine($"TotalInterest: {d.TotalInterest:N2}");
                sb.AppendLine($"FinalAmount: {d.FinalAmount:N2}");
                sb.AppendLine($"EffectiveRate: {d.EffectiveRate:F2}%");
                sb.AppendLine($"MonthlyIncome: {d.MonthlyIncome:N2}");
                sb.AppendLine();
                sb.AppendLine("Schedule:");
                sb.AppendLine("Period;BalanceStart;Interest;Payout;BalanceEnd");
                foreach (var row in d.Schedule)
                {
                    sb.AppendLine($"{row.Period};{row.BalanceStart};{row.Interest};{row.Payout};{row.BalanceEnd}");
                }

                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show($"Файл успішно збережено:\n{dlg.FileName}", "Збережено", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ======================== ДОПОМІЖНІ МЕТОДИ ========================

        private static string FormatMoney(double value)
        {
            // Use current culture when formatting currency-like values
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:N2} грн", value);
        }

        private static double ParseMoney(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return 0;

            // Remove currency tokens and trim
            s = s.Replace("грн", "").Replace("₴", "").Trim();

            // Remove ordinary spaces and non-breaking spaces used as thousand separators
            s = s.Replace("\u00A0", "").Replace(" ", "");

            // Try parse using current culture first (matches FormatMoney), then fall back to Invariant
            if (double.TryParse(s, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.CurrentCulture, out double v))
                return v;

            if (double.TryParse(s, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out v))
                return v;

            // As a last resort, normalize comma to dot and try invariant
            var alt = s.Replace(',', '.');
            return double.TryParse(alt, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        // Culture-aware input parsing for TextBox numeric values
        private static bool TryParseInputDouble(string input, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Remove common non-numeric tokens
            var s = input.Replace("грн", "").Replace("₴", "").Trim();
            s = s.Replace("\u00A0", "").Replace(" ", "");

            // Try current culture first
            if (double.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out value))
                return true;

            // Then invariant with both comma and dot variants
            if (double.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out value))
                return true;

            var alt = s.Replace(',', '.');
            return double.TryParse(alt, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Помилка введення", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
