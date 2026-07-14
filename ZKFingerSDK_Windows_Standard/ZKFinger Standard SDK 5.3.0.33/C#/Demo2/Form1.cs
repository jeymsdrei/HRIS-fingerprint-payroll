using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using libzkfpcsharp;
using System.Runtime.InteropServices;
using System.Threading;
using System.IO;
using Sample;
using Demo.Controls;
using Demo.UI;
using Demo.Data;

namespace Demo
{
    public partial class Form1 : Form
    {
        IntPtr mDevHandle = IntPtr.Zero;
        IntPtr mDBHandle = IntPtr.Zero;
        IntPtr FormHandle = IntPtr.Zero;
        bool bIsTimeToDie = false;
        bool IsRegister = false;
        bool bIdentify = true;
        byte[] FPBuffer;
        int RegisterCount = 0;
        const int REGISTER_FINGER_COUNT = 3;

        byte[][] RegTmps = new byte[3][];
        byte[] RegTmp = new byte[2048];
        byte[] CapTmp = new byte[2048];
        int cbCapTmp = 2048;
        int cbRegTmp = 0;
        int iFid = 1;
        Thread captureThread = null;

        private int mfpWidth = 0;
        private int mfpHeight = 0;

        const int MESSAGE_CAPTURED_OK = 0x0400 + 6;

        private Image _lastFpImage = null;
        private ToastNotification _toast;
        private bool _initializing = false;
        private DatabaseHelper _db;
        private string _pendingAction = "Time In";
        private bool _fpLoaded = false;
        private System.Windows.Forms.Timer timerReconnect;

        [DllImport("user32.dll", EntryPoint = "SendMessageA")]
        public static extern int SendMessage(IntPtr hwnd, int wMsg, IntPtr wParam, IntPtr lParam);

        public Form1()
        {
            InitializeComponent();
            _db = new DatabaseHelper();
            _db.LoadAll();
            _toast = new ToastNotification(this);
            timerReconnect = new System.Windows.Forms.Timer();
            timerReconnect.Interval = 3000;
            timerReconnect.Tick += timerReconnect_Tick;
            InitializeNavigation();
            InitializeClock();
            InitializeAnimations();
            InitializeScannerUI();
        }

        private void bnInit_Click(object sender, EventArgs e)
        {
            cmbIdx.Items.Clear();
            int ret = zkfperrdef.ZKFP_ERR_OK;
            if ((ret = zkfp2.Init()) == zkfperrdef.ZKFP_ERR_OK)
            {
                int nCount = zkfp2.GetDeviceCount();
                if (nCount > 0)
                {
                    for (int i = 0; i < nCount; i++)
                    {
                        cmbIdx.Items.Add(i.ToString());
                    }
                    cmbIdx.SelectedIndex = 0;
                    bnInit.Enabled = false;
                    bnFree.Enabled = true;
                    bnOpen.Enabled = true;
                }
                else
                {
                    zkfp2.Terminate();
                    FingerprintLogger.Error("bnInit_Click | No device connected");
                    MessageBox.Show("No device connected!");
                }
            }
            else
            {
                FingerprintLogger.SdkError("bnInit_Click | Init", ret);
                MessageBox.Show("Initialize fail, ret=" + ret + " !");
            }
        }

        private void bnFree_Click(object sender, EventArgs e)
        {
            FingerprintLogger.Info("bnFree_Click | SDK terminated");
            zkfp2.Terminate();
            cbRegTmp = 0;
            bnInit.Enabled = true;
            bnFree.Enabled = false;
            bnOpen.Enabled = false;
            bnClose.Enabled = false;
            bnEnroll.Enabled = false;
            bnVerify.Enabled = false;
            bnIdentify.Enabled = false;
        }

        private void bnOpen_Click(object sender, EventArgs e)
        {
            int ret = zkfp.ZKFP_ERR_OK;
            if (IntPtr.Zero == (mDevHandle = zkfp2.OpenDevice(cmbIdx.SelectedIndex)))
            {
                FingerprintLogger.SdkError("bnOpen_Click | OpenDevice", mDevHandle, "index=" + cmbIdx.SelectedIndex);
                MessageBox.Show("OpenDevice fail");
                return;
            }
            if (IntPtr.Zero == (mDBHandle = zkfp2.DBInit()))
            {
                FingerprintLogger.Error("bnOpen_Click | DBInit returned null handle");
                MessageBox.Show("Init DB fail");
                zkfp2.CloseDevice(mDevHandle);
                mDevHandle = IntPtr.Zero;
                return;
            }
            bnInit.Enabled = false;
            bnFree.Enabled = true;
            bnOpen.Enabled = false;
            bnClose.Enabled = true;
            bnEnroll.Enabled = true;
            bnVerify.Enabled = true;
            bnIdentify.Enabled = true;
            RegisterCount = 0;
            cbRegTmp = 0;
            iFid = 1;
            for (int i = 0; i < 3; i++)
            {
                RegTmps[i] = new byte[2048];
            }
            byte[] paramValue = new byte[4];
            int size = 4;
            zkfp2.GetParameters(mDevHandle, 1, paramValue, ref size);
            zkfp2.ByteArray2Int(paramValue, ref mfpWidth);

            size = 4;
            zkfp2.GetParameters(mDevHandle, 2, paramValue, ref size);
            zkfp2.ByteArray2Int(paramValue, ref mfpHeight);

            FPBuffer = new byte[mfpWidth * mfpHeight];

            captureThread = new Thread(new ThreadStart(DoCapture));
            captureThread.IsBackground = true;
            captureThread.Start();
            bIsTimeToDie = false;
            textRes.Text = "Open succ";
        }

        private void DoCapture()
        {
            while (!bIsTimeToDie)
            {
                cbCapTmp = 2048;
                int ret = zkfp2.AcquireFingerprint(mDevHandle, FPBuffer, CapTmp, ref cbCapTmp);
                if (ret == zkfp.ZKFP_ERR_OK)
                {
                    SendMessage(FormHandle, MESSAGE_CAPTURED_OK, IntPtr.Zero, IntPtr.Zero);
                }
                Thread.Sleep(200);
            }
        }

        protected override void DefWndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case MESSAGE_CAPTURED_OK:
                    {
                        MemoryStream ms = new MemoryStream();
                        BitmapFormat.GetBitmap(FPBuffer, mfpWidth, mfpHeight, ref ms);
                        Bitmap bmp = new Bitmap(ms);
                        this.picFPImg.Image = bmp;
                        _lastFpImage = bmp;
                        if (IsRegister)
                        {
                            int ret = zkfp.ZKFP_ERR_OK;
                            int fid = 0, score = 0;
                            ret = zkfp2.DBIdentify(mDBHandle, CapTmp, ref fid, ref score);
                            if (zkfp.ZKFP_ERR_OK == ret)
                            {
                                textRes.Text = "This finger was already register by " + fid + "!";
                                return;
                            }
                            if (RegisterCount > 0 && zkfp2.DBMatch(mDBHandle, CapTmp, RegTmps[RegisterCount - 1]) <= 0)
                            {
                                FingerprintLogger.Warning("DefWndProc | DBMatch mismatch during enrollment");
                                textRes.Text = "Please press the same finger 3 times for the enrollment";
                                return;
                            }
                            Array.Copy(CapTmp, RegTmps[RegisterCount], cbCapTmp);
                            String strBase64 = zkfp2.BlobToBase64(CapTmp, cbCapTmp);
                            byte[] blob = zkfp2.Base64ToBlob(strBase64);
                            RegisterCount++;
                            textRes.Text = "RegisterCount=" + RegisterCount + " cbCapTmp=" + cbCapTmp + " cbRegTmp=" + cbRegTmp;
                            if (RegisterCount >= REGISTER_FINGER_COUNT)
                            {
                                RegisterCount = 0;
                                int mergeRet = zkfp2.DBMerge(mDBHandle, RegTmps[0], RegTmps[1], RegTmps[2], RegTmp, ref cbRegTmp);
                                textRes.Text = "DBMerge ret=" + mergeRet + " cbRegTmp=" + cbRegTmp;
                                if (zkfp.ZKFP_ERR_OK == mergeRet)
                                {
                                    int addRet = zkfp2.DBAdd(mDBHandle, iFid, RegTmp);
                                    textRes.Text = "DBAdd ret=" + addRet + " fid=" + iFid;
                                    if (zkfp.ZKFP_ERR_OK == addRet)
                                    {
                                        int savedFid = iFid;
                                        iFid++;
                                        textRes.Text = "enroll succ fid=" + savedFid;
                                        SaveFingerprintToDB(savedFid);
                                        ResetRegistrationForm();
                                    }
                                    else
                                    {
                                        FingerprintLogger.SdkError("DefWndProc | DBAdd", addRet);
                                        textRes.Text = "enroll fail, DBAdd error=" + addRet;
                                    }
                                }
                                else
                                {
                                    FingerprintLogger.SdkError("DefWndProc | DBMerge", mergeRet);
                                    textRes.Text = "enroll fail, DBMerge error=" + mergeRet;
                                }
                                IsRegister = false;
                                return;
                            }
                            else
                            {
                                textRes.Text = "You need to press the " + (REGISTER_FINGER_COUNT - RegisterCount) + " times fingerprint";
                            }
                        }
                        else
                        {
                            if (cbRegTmp <= 0)
                            {
                                textRes.Text = "Please register your finger first!";
                                return;
                            }
                            if (bIdentify)
                            {
                                int ret = zkfp.ZKFP_ERR_OK;
                                int fid = 0, score = 0;
                                ret = zkfp2.DBIdentify(mDBHandle, CapTmp, ref fid, ref score);
                                if (zkfp.ZKFP_ERR_OK == ret)
                                {
                                    textRes.Text = "Identify succ, fid= " + fid + ",score=" + score + "!";
                                    ProcessAttendance(fid);
                                    return;
                                }
                                else
                                {
                                    FingerprintLogger.SdkError("DefWndProc | DBIdentify", ret);
                                    textRes.Text = "Identify fail, ret= " + ret;
                                    return;
                                }
                            }
                            else
                            {
                                int ret = zkfp2.DBMatch(mDBHandle, CapTmp, RegTmp);
                                if (0 < ret)
                                {
                                    textRes.Text = "Match finger succ, score=" + ret + "!";
                                    return;
                                }
                                else
                                {
                                    FingerprintLogger.SdkError("DefWndProc | DBMatch", ret);
                                    textRes.Text = "Match finger fail, ret= " + ret;
                                    return;
                                }
                            }
                        }
                    }
                    break;

                default:
                    base.DefWndProc(ref m);
                    break;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            FormHandle = this.Handle;
            picFPImg.Parent = fpScanner;
            picFPImg.Location = new Point(60, 60);
            picFPImg.Size = new Size(200, 240);
            picFPImg.Visible = true;
            BeginInvoke(new MethodInvoker(() =>
            {
                TryAutoInitialize();
                if (mDevHandle == IntPtr.Zero)
                {
                    FingerprintLogger.Info("Form1_Load | Initial connect failed, starting retry timer");
                    timerReconnect.Start();
                }
            }));
        }

        private void CloseDevice()
        {
            bIsTimeToDie = true;
            if (captureThread != null && captureThread.IsAlive)
                captureThread.Join(1000);
            captureThread = null;
            if (IntPtr.Zero != mDevHandle)
            {
                zkfp2.CloseDevice(mDevHandle);
                mDevHandle = IntPtr.Zero;
            }
            mDBHandle = IntPtr.Zero;
            bIsTimeToDie = false;
            FingerprintLogger.Info("CloseDevice | Device closed");
        }

        private void bnClose_Click(object sender, EventArgs e)
        {
            CloseDevice();
            RegisterCount = 0;
            Thread.Sleep(1000);
            bnInit.Enabled = false;
            bnFree.Enabled = true;
            bnOpen.Enabled = true;
            bnClose.Enabled = false;
            bnEnroll.Enabled = false;
            bnVerify.Enabled = false;
            bnIdentify.Enabled = false;
        }

        private void bnEnroll_Click(object sender, EventArgs e)
        {
            if (!IsRegister)
            {
                IsRegister = true;
                RegisterCount = 0;
                cbRegTmp = 0;
                textRes.Text = "Please press your finger 3 times!";
            }
        }

        private void bnIdentify_Click(object sender, EventArgs e)
        {
            if (!bIdentify)
            {
                bIdentify = true;
                textRes.Text = "Please press your finger!";
            }
        }

        private void bnVerify_Click(object sender, EventArgs e)
        {
            if (bIdentify)
            {
                bIdentify = false;
                textRes.Text = "Please press your finger!";
            }
        }

        private void InitializeNavigation()
        {
            btnNavAttendance.Click += (s, e) => ShowPage(0);
            btnNavRegister.Click += (s, e) => ShowPage(1);
            btnNavDevice.Click += (s, e) => ShowPage(2);
            btnNavSettings.Click += (s, e) => ShowPage(3);
            ShowPage(0);
        }

        private void InitializeClock()
        {
            timerClock.Start();
            lblTopClock.Text = DateTime.Now.ToString("HH:mm:ss");
            lblTopDate.Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
        }

        private void InitializeAnimations()
        {
            timerAnimation.Start();
        }

        private void InitializeScannerUI()
        {
            fpScanner.ScannerState = ScannerState.Idle;
            lblScannerStatus.Text = "Place your finger on the scanner";
            lblScannerStatus.ForeColor = Color.FromArgb(148, 163, 184);
            UpdateDeviceStatus("Disconnected", ThemeManager.Error);
        }

        private void TryAutoInitialize()
        {
            if (_initializing) return;
            _initializing = true;

            try
            {
                if (mDevHandle != IntPtr.Zero || mDBHandle != IntPtr.Zero)
                {
                    bIsTimeToDie = true;
                    if (captureThread != null && captureThread.IsAlive)
                        captureThread.Join(1000);
                    captureThread = null;
                    if (mDevHandle != IntPtr.Zero)
                    {
                        zkfp2.CloseDevice(mDevHandle);
                        mDevHandle = IntPtr.Zero;
                    }
                    mDBHandle = IntPtr.Zero;
                    bIsTimeToDie = false;
                    RegisterCount = 0;
                    cbRegTmp = 0;
                }

                int ret = zkfp2.Init();
                if (ret != zkfperrdef.ZKFP_ERR_OK && ret != zkfperrdef.ZKFP_ERR_ALREADY_INIT)
                {
                    FingerprintLogger.SdkError("TryAutoInitialize | Init", ret);
                    UpdateDeviceStatus("Disconnected", ThemeManager.Error);
                    UpdateStatusBar();
                    _initializing = false;
                    return;
                }

                lblSdkStatus.Text = "SDK: Ready";
                int nCount = 0;
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    nCount = zkfp2.GetDeviceCount();
                    if (nCount > 0) break;
                    FingerprintLogger.Warning("TryAutoInitialize | Device scan attempt " + attempt + "/5 returned 0");
                    Thread.Sleep(500);
                }

                if (nCount <= 0)
                {
                    FingerprintLogger.Warning("TryAutoInitialize | No device found after 5 attempts");
                    UpdateDeviceStatus("Disconnected", ThemeManager.Error);
                    UpdateStatusBar();
                    _initializing = false;
                    return;
                }

                cmbIdx.Items.Clear();
                for (int i = 0; i < nCount; i++)
                    cmbIdx.Items.Add(i.ToString());
                cmbIdx.SelectedIndex = 0;

                mDevHandle = zkfp2.OpenDevice(0);
                if (mDevHandle == IntPtr.Zero)
                {
                    FingerprintLogger.SdkError("TryAutoInitialize | OpenDevice", mDevHandle, "index=0");
                    UpdateDeviceStatus("Disconnected", ThemeManager.Error);
                    UpdateStatusBar();
                    _initializing = false;
                    return;
                }

                mDBHandle = zkfp2.DBInit();
                if (mDBHandle == IntPtr.Zero)
                {
                    FingerprintLogger.Error("TryAutoInitialize | DBInit returned null handle");
                    zkfp2.CloseDevice(mDevHandle);
                    mDevHandle = IntPtr.Zero;
                    UpdateDeviceStatus("Disconnected", ThemeManager.Error);
                    UpdateStatusBar();
                    _initializing = false;
                    return;
                }

                RegisterCount = 0; cbRegTmp = 0; iFid = 1;
                for (int i = 0; i < 3; i++)
                    RegTmps[i] = new byte[2048];

                byte[] paramValue = new byte[4]; int size = 4;
                zkfp2.GetParameters(mDevHandle, 1, paramValue, ref size);
                zkfp2.ByteArray2Int(paramValue, ref mfpWidth);
                size = 4;
                zkfp2.GetParameters(mDevHandle, 2, paramValue, ref size);
                zkfp2.ByteArray2Int(paramValue, ref mfpHeight);
                FPBuffer = new byte[mfpWidth * mfpHeight];

                captureThread = new Thread(new ThreadStart(DoCapture));
                captureThread.IsBackground = true;
                captureThread.Start();
                bIsTimeToDie = false;
                textRes.Text = "Open succ";

                LoadFingerprintsFromDB();
                UpdateDeviceStatus("Connected", ThemeManager.Success);
                UpdateStatusBar();
                _toast.Show("Device connected", ToastNotification.ToastType.Success);
                FingerprintLogger.Info("TryAutoInitialize | Device connected successfully");
            }
            catch (Exception ex)
            {
                FingerprintLogger.Error("TryAutoInitialize | Exception", ex);
                UpdateDeviceStatus("Disconnected", ThemeManager.Error);
                UpdateStatusBar();
            }
            _initializing = false;
        }

        private void UpdateStatusBar()
        {
            if (mDevHandle != IntPtr.Zero)
            {
                lblSdkStatus.Text = "SDK: Ready";
                lblDbStatus.Text = "Database: Initialized";
                lblConnectionStatus.Text = "Device: Connected";
                lblConnectionStatus.ForeColor = ThemeManager.Success;
            }
            else
            {
                lblSdkStatus.Text = "SDK: Ready";
                lblDbStatus.Text = "Database: Not initialized";
                lblConnectionStatus.Text = "Device: Disconnected";
                lblConnectionStatus.ForeColor = ThemeManager.Error;
            }
        }

        private void UpdateDeviceStatus(string status, Color color)
        {
            lblTopConnStatus.Text = status;
            lblTopConnStatus.ForeColor = color;
            lblTopConnDot.BackColor = color;
        }

        private void ShowPage(int index)
        {
            pnlAttendance.Visible = (index == 0);
            pnlRegister.Visible = (index == 1);
            pnlDevice.Visible = (index == 2);
            pnlSettings.Visible = (index == 3);

            btnNavAttendance.IsActive = (index == 0);
            btnNavRegister.IsActive = (index == 1);
            btnNavDevice.IsActive = (index == 2);
            btnNavSettings.IsActive = (index == 3);

            if (index == 1) AutoGenerateEmployeeId();
            if (index == 2) UpdateDeviceInfo();
        }

        private void UpdateDeviceInfo()
        {
            lblDevSdkVer.Text = "ZKFinger 5.3.0.33";
            lblDevReaderModel.Text = mDevHandle != IntPtr.Zero ? "ZKTeco USB" : "Not connected";
            lblDevUsb.Text = mDevHandle != IntPtr.Zero ? "Active (USB)" : "Disconnected";
            lblDevDbStatus.Text = mDBHandle != IntPtr.Zero ? "Initialized" : "Not initialized";
            lblDevRegUsers.Text = _db.Employees.Count.ToString();
            lblDevRegFp.Text = _db.FingerprintCount.ToString();
            lblDevConnectionStatus.Text = mDevHandle != IntPtr.Zero ? "Connected" : "Disconnected";
            lblDevConnectionStatus.ForeColor = mDevHandle != IntPtr.Zero ? ThemeManager.Success : ThemeManager.Error;
            lblDevStatusText.Text = mDevHandle != IntPtr.Zero ? "Online" : "Offline";
            lblDevStatusText.ForeColor = mDevHandle != IntPtr.Zero ? ThemeManager.Primary : ThemeManager.Error;
            lblDevHealthValue.Text = mDevHandle != IntPtr.Zero ? "Excellent" : "N/A";
            lblDevHealthValue.ForeColor = mDevHandle != IntPtr.Zero ? ThemeManager.Success : ThemeManager.TextSecondary;
        }

        private void btnNavAttendance_Click(object sender, EventArgs e) { ShowPage(0); }
        private void btnNavRegister_Click(object sender, EventArgs e) { ShowPage(1); }
        private void btnNavDevice_Click(object sender, EventArgs e) { ShowPage(2); }
        private void btnNavSettings_Click(object sender, EventArgs e) { ShowPage(3); }

        private void btnTimeIn_Click(object sender, EventArgs e)
        {
            if (mDevHandle == IntPtr.Zero)
            {
                _toast.Show("Connect device first", ToastNotification.ToastType.Warning);
                return;
            }
            if (cbRegTmp <= 0)
            {
                _toast.Show("No fingerprints registered", ToastNotification.ToastType.Warning);
                return;
            }
            bIdentify = true;
            _pendingAction = "Time In";
            UpdateScannerState("Place your finger for Time In", ThemeManager.Primary);
        }

        private void btnTimeOut_Click(object sender, EventArgs e)
        {
            if (mDevHandle == IntPtr.Zero)
            {
                _toast.Show("Connect device first", ToastNotification.ToastType.Warning);
                return;
            }
            if (cbRegTmp <= 0)
            {
                _toast.Show("No fingerprints registered", ToastNotification.ToastType.Warning);
                return;
            }
            bIdentify = true;
            _pendingAction = "Time Out";
            UpdateScannerState("Place your finger for Time Out", ThemeManager.Primary);
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            lblAttName.Text = "No employee detected";
            lblAttResult.Text = "Ready";
            lblAttResult.ForeColor = ThemeManager.TextSecondary;
            lblScannerStatus.Text = "Place your finger on the scanner";
            lblScannerStatus.ForeColor = Color.FromArgb(148, 163, 184);
            fpScanner.ScannerState = ScannerState.Idle;
            picAttPhoto.Image = null;
            picFPImg.Image = null;
        }

        private void AutoGenerateEmployeeId()
        {
            int nextId = _db.Employees.Count + 1;
            txtEmployeeId.Text = nextId.ToString();
        }

        private void btnRegisterNew_Click(object sender, EventArgs e)
        {
            string empId = txtEmployeeId.Text.Trim();
            if (string.IsNullOrEmpty(empId) || string.IsNullOrEmpty(txtFirstName.Text.Trim()))
            {
                _toast.Show("Employee ID and First Name are required", ToastNotification.ToastType.Warning);
                return;
            }
            bnEnroll_Click(sender, e);
            progressEnroll.Value = 0;
            lblEnrollStep.Text = "Press finger 1 of 3";
            lblQuality.Text = "Fingerprint Quality: Waiting...";
            UpdateScannerState("Enrollment started", ThemeManager.Primary);
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetRegistrationForm();
        }

        private void ResetRegistrationForm()
        {
            txtEmployeeId.Clear(); txtFirstName.Clear(); txtMiddleName.Clear();
            txtLastName.Clear(); txtDepartment.Clear(); txtPosition.Clear();
            txtEmail.Clear(); txtPhone.Clear();
            picPhoto.Image = null;
            progressEnroll.Value = 0;
            lblEnrollStep.Text = "Press finger 1 of 3";
            lblQuality.Text = "Fingerprint Quality: Waiting...";
            IsRegister = false;
            RegisterCount = 0;
            cbRegTmp = 0;
            AutoGenerateEmployeeId();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            IsRegister = false;
            RegisterCount = 0;
            cbRegTmp = 0;
            progressEnroll.Value = 0;
            lblEnrollStep.Text = "Press finger 1 of 3";
            UpdateScannerState("Enrollment cancelled", Color.FromArgb(148, 163, 184));
            ShowPage(1);
        }

        private void btnUploadPhoto_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                dlg.Title = "Select Employee Photo";
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    picPhoto.Image = Image.FromFile(dlg.FileName);
                }
            }
        }

        private void timerReconnect_Tick(object sender, EventArgs e)
        {
            if (mDevHandle != IntPtr.Zero)
            {
                timerReconnect.Stop();
                return;
            }
            TryAutoInitialize();
            if (mDevHandle != IntPtr.Zero)
            {
                timerReconnect.Stop();
                UpdateDeviceInfo();
            }
        }

        private void btnRefreshDevice_Click(object sender, EventArgs e)
        {
            if (mDevHandle == IntPtr.Zero)
                TryAutoInitialize();
            UpdateDeviceInfo();
        }

        private void timerClock_Tick(object sender, EventArgs e)
        {
            lblTopClock.Text = DateTime.Now.ToString("HH:mm:ss");
            lblTopDate.Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
            lblAttTime.Text = DateTime.Now.ToString("HH:mm:ss");
            lblAttDate.Text = DateTime.Now.ToString("dddd, MMMM dd, yyyy");
        }

        private void timerAnimation_Tick(object sender, EventArgs e)
        {
            string status = textRes.Text;

            if (status.StartsWith("enroll succ"))
            {
                progressEnroll.Value = 100;
                lblEnrollStep.Text = "Enrollment Successful!";
                UpdateScannerState("Enrollment completed", ThemeManager.Success);
                return;
            }

            if (IsRegister)
            {
                UpdateScannerState("Scanning...", ThemeManager.Primary);

                if (RegisterCount == 0)
                {
                    progressEnroll.Value = 0;
                    lblEnrollStep.Text = "Press finger 1 of 3";
                }
                else if (RegisterCount == 1)
                {
                    progressEnroll.Value = 33;
                    lblEnrollStep.Text = "Press finger 2 of 3";
                }
                else if (RegisterCount == 2)
                {
                    progressEnroll.Value = 66;
                    lblEnrollStep.Text = "Press finger 3 of 3";
                }
                return;
            }

            if (string.IsNullOrEmpty(status) || status == "Open succ")
            {
                if (fpScanner.ScannerState != ScannerState.Idle)
                {
                    fpScanner.ScannerState = ScannerState.Idle;
                    lblScannerStatus.Text = "Place your finger on the scanner";
                    lblScannerStatus.ForeColor = Color.FromArgb(148, 163, 184);
                }
                return;
            }

            if (status.Contains("succ") || status.Contains("Welcome"))
            {
                UpdateScannerState("Verified", ThemeManager.Success);
                lblAttResult.Text = status;
                lblAttResult.ForeColor = ThemeManager.Success;
                return;
            }

            if (status.Contains("fail") || status.Contains("already register"))
            {
                UpdateScannerState("Failed", ThemeManager.Error);
                lblAttResult.Text = status;
                lblAttResult.ForeColor = ThemeManager.Error;
                return;
            }

            if (status.Contains("Please press"))
            {
                UpdateScannerState("Scanning...", ThemeManager.Primary);
                return;
            }
        }

        private void UpdateScannerState(string message, Color color)
        {
            lblScannerStatus.Text = message;
            lblScannerStatus.ForeColor = color;

            if (color == ThemeManager.Success)
                fpScanner.ScannerState = ScannerState.Verified;
            else if (color == ThemeManager.Error)
                fpScanner.ScannerState = ScannerState.Failed;
            else if (message.Contains("finger") || message.Contains("Scanning"))
                fpScanner.ScannerState = ScannerState.Scanning;
            else
                fpScanner.ScannerState = ScannerState.Idle;
        }

        private void UpdateEmployeeInfo(Employee emp)
        {
            if (emp != null)
            {
                lblAttName.Text = string.Format("{0} {1}", emp.FirstName, emp.LastName);
                lblAttDepartment.Text = emp.Department;
                lblAttPosition.Text = emp.Position;
            }
        }

        private void ShowEmployeePhoto(string photoPath)
        {
            if (!string.IsNullOrEmpty(photoPath) && File.Exists(photoPath))
            {
                try { picAttPhoto.Image = Image.FromFile(photoPath); }
                catch { picAttPhoto.Image = null; }
            }
            else
            {
                picAttPhoto.Image = null;
            }
        }

        private void SaveFingerprintToDB(int fid)
        {
            string templateBase64 = zkfp2.BlobToBase64(RegTmp, cbRegTmp);
            string empId = txtEmployeeId.Text.Trim();
            if (string.IsNullOrEmpty(empId)) empId = fid.ToString();

            _db.AddFingerprint(new FingerprintRecord
            {
                FingerprintID = fid,
                EmployeeID = empId,
                TemplateBase64 = templateBase64,
                RegisterDate = DateTime.Now
            });

            string photoPath = "";
            if (picPhoto.Image != null)
            {
                string photoDir = Path.Combine(Path.Combine(Application.StartupPath, "data"), "photos");
                Directory.CreateDirectory(photoDir);
                photoPath = Path.Combine(photoDir, empId + ".jpg");
                picPhoto.Image.Save(photoPath, System.Drawing.Imaging.ImageFormat.Jpeg);
            }

            Employee emp = new Employee
            {
                EmployeeID = empId,
                FirstName = txtFirstName.Text.Trim(),
                MiddleName = txtMiddleName.Text.Trim(),
                LastName = txtLastName.Text.Trim(),
                Department = txtDepartment.Text.Trim(),
                Position = txtPosition.Text.Trim(),
                Email = txtEmail.Text.Trim(),
                Phone = txtPhone.Text.Trim(),
                PhotoPath = photoPath
            };

            _db.AddEmployee(emp);
            _db.SaveFingerprints();
            _db.SaveEmployees();
            WriteEmployeeBridge(empId, emp.FirstName, emp.LastName);

            _toast.Show("Fingerprint saved for " + empId, ToastNotification.ToastType.Success);
        }

        private void LoadFingerprintsFromDB()
        {
            if (_fpLoaded) return;
            _fpLoaded = true;

            int loadedCount = 0;
            foreach (var fp in _db.Fingerprints)
            {
                byte[] template = zkfp2.Base64ToBlob(fp.TemplateBase64);
                int ret = zkfp2.DBAdd(mDBHandle, fp.FingerprintID, template);
                if (ret == zkfp.ZKFP_ERR_OK)
                {
                    loadedCount++;
                }
                else
                {
                    FingerprintLogger.SdkError("LoadFingerprintsFromDB | DBAdd fid=" + fp.FingerprintID, ret);
                }
            }

            iFid = _db.GetNextFingerprintId();
            if (iFid < 1) iFid = 1;

            textRes.Text = "Loaded " + loadedCount + " fingerprints, next fid=" + iFid;
            lblDbStatus.Text = "DB: " + _db.FingerprintCount + " templates";
            lblFpCount.Text = "Fingerprints: " + _db.FingerprintCount;

            if (loadedCount > 0)
            {
                cbRegTmp = 2048;
            }
        }

        private void ProcessAttendance(int fid)
        {
            var emp = _db.FindEmployeeByFingerprintId(fid);
            if (emp != null)
            {
                UpdateEmployeeInfo(emp);
                ShowEmployeePhoto(emp.PhotoPath);
                string action = _pendingAction;
                var record = new AttendanceRecord
                {
                    EmployeeID = emp.EmployeeID,
                    DateTime = DateTime.Now,
                    Action = action
                };
                _db.AddAttendance(record);
                _db.SaveAttendance();
                WriteAttendanceBridge(record);
                lblAttResult.Text = string.Format("{0} Successful - {1}",
                    action, DateTime.Now.ToString("HH:mm:ss"));
                lblAttResult.ForeColor = ThemeManager.Success;
            }
            else
            {
                FingerprintLogger.Warning("ProcessAttendance | Employee #" + fid + " not found in DB");
                lblAttName.Text = "Employee #" + fid + " (not registered in DB)";
                picAttPhoto.Image = null;
                lblAttResult.Text = "Verified";
                lblAttResult.ForeColor = ThemeManager.Success;
            }
        }

        private void WriteAttendanceBridge(AttendanceRecord record)
        {
            try
            {
                string bridgeDir = Path.Combine(Path.GetTempPath(), "BiometricBridge");
                Directory.CreateDirectory(bridgeDir);
                string bridgePath = Path.Combine(bridgeDir, "fingerprint_bridge.json");
                string json = string.Format("{{\"EmployeeID\":\"{0}\",\"DateTime\":\"{1:yyyy-MM-dd HH:mm:ss}\",\"Action\":\"{2}\"}}{3}",
                    record.EmployeeID, record.DateTime, record.Action, Environment.NewLine);
                File.AppendAllText(bridgePath, json);
            }
            catch (Exception ex)
            {
                FingerprintLogger.Error("WriteAttendanceBridge | Failed", ex);
            }
        }

        private void WriteEmployeeBridge(string empId, string firstName, string lastName)
        {
            try
            {
                string bridgeDir = Path.Combine(Path.GetTempPath(), "BiometricBridge");
                Directory.CreateDirectory(bridgeDir);
                string bridgePath = Path.Combine(bridgeDir, "fingerprint_bridge.json");
                string json = string.Format("{{\"EmployeeID\":\"{0}\",\"FirstName\":\"{1}\",\"LastName\":\"{2}\",\"Action\":\"Register\"}}{3}",
                    empId, firstName, lastName, Environment.NewLine);
                File.AppendAllText(bridgePath, json);
            }
            catch (Exception ex)
            {
                FingerprintLogger.Error("WriteEmployeeBridge | Failed", ex);
            }
        }

        private void chkAnimations_CheckedChanged(object sender, EventArgs e)
        {
            timerAnimation.Enabled = chkAnimations.Checked;
        }

        private void cmbTheme_SelectedIndexChanged(object sender, EventArgs e)
        {
            string theme = cmbTheme.SelectedItem.ToString();
            ThemeManager.ApplyTheme(this, AppTheme.Cyber);
            _toast.Show("Theme changed to " + theme, ToastNotification.ToastType.Success);
        }



        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            FingerprintLogger.Info("OnFormClosing | Application shutting down");
            timerReconnect.Stop();
            _db.SaveFingerprints();
            _db.SaveEmployees();
            _db.SaveAttendance();
            CloseDevice();
            zkfp2.Terminate();
            base.OnFormClosing(e);
        }
    }


}
