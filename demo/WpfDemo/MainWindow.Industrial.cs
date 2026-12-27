using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Input.Date;
using ZeroUI.Core.Scene;
using ZeroUI.Core.Theme;
using ZeroUI.Core.Signal;
using ZeroUI.Core.Memory;
using ZeroUI.Core.Automation;
using ZeroUI.Core.Pivot;
using ZeroUI.Core.Range;
using ZeroUI.Demo.Data;
using ZeroUI.Wpf.Range;
using ZeroUI.Wpf.Charts.Model;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Industrial;
using ZeroUI.Wpf.Docking;
using ZeroUI.Wpf.Diagram;
using ZeroUI.Wpf.DataGrid;
using ZeroUI.Wpf.Charts;
using ZeroUI.Wpf.Navigation;
using ZeroUI.Wpf.Overlays;
using ZeroUI.Wpf.Reporting;
using ZeroUI.Wpf.Feedback;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Scada.Safety;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Scada;
using ZeroUI.Core.Notification;
using ZeroUI.Wpf.Rendering;
using ZeroUI.Wpf.Layout;

namespace ZeroUI.Samples.WpfDemo
{
    public partial class MainWindow : Window
    {
        #region Dock Manager & P&ID Diagram Setup

        private ZDiagramCanvas? _diagramCanvas;

        private void SetupDockAndDiagram()
        {
            // Left Toolbox Panel
            var leftPanel = new ZDockPanelControl { Title = "Toolbox & Asset Library", DockPosition = DockPosition.Left, PanelKey = "ToolboxPanel" };
            var toolboxStack = new StackPanel { Margin = new Thickness(12) };
            toolboxStack.Children.Add(new TextBlock { Text = "📐 Process Library", FontWeight = FontWeights.Bold, Foreground = ZeroWpfTheme.TextPrimary, Margin = new Thickness(0, 0, 0, 8) });
            toolboxStack.Children.Add(new TextBlock { Text = "• Primary Buffer Tank (TK-101)\n• Centrifugal Feed Pump (P-201)\n• Proportional Control Valve (XV-301)\n• Exothermic Reactor Vessel (RX-401)\n• RTD Temperature Sensor (TE-501)", Foreground = ZeroWpfTheme.TextSecondary, LineHeight = 20 });
            leftPanel.Content = toolboxStack;
            DemoDockManager.AddPanel(leftPanel);

            // Center Document: DiagramCanvas
            var centerDoc = new ZDockPanelControl { Title = "P&ID Process Diagram Loop", DockPosition = DockPosition.Document, PanelKey = "DiagramDoc" };
            _diagramCanvas = new ZDiagramCanvas();
            centerDoc.Content = _diagramCanvas;
            DemoDockManager.AddPanel(centerDoc);

            // Bottom Output Panel
            var bottomPanel = new ZDockPanelControl { Title = "Output & Fieldbus Telemetry", DockPosition = DockPosition.Bottom, PanelKey = "OutputPanel" };
            var outputBox = new TextBox
            {
                IsReadOnly = true,
                Background = ZeroWpfTheme.BgInput,
                Foreground = ZeroWpfTheme.TextSecondary,
                BorderThickness = new Thickness(0),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Text = "[SYS] Process loop initialized. Baud: 115200. OPC-UA server listening on opc.tcp://10.0.1.50:4840\n[DIAG] Single-Visual Diagram engine ready. Drag nodes or connect port dots to route pipes."
            };
            bottomPanel.Content = outputBox;
            DemoDockManager.AddPanel(bottomPanel);

            // Right Properties Panel
            var rightPanel = new ZDockPanelControl { Title = "Node Inspector", DockPosition = DockPosition.Right, PanelKey = "InspectorPanel" };
            var rightStack = new StackPanel { Margin = new Thickness(12) };
            var lblInspector = new TextBlock { Text = "Select a diagram node to inspect parameters", TextWrapping = TextWrapping.Wrap, Foreground = ZeroWpfTheme.TextMuted };
            rightStack.Children.Add(lblInspector);
            rightPanel.Content = rightStack;
            DemoDockManager.AddPanel(rightPanel);

            // Connect diagram selection event to update inspector
            _diagramCanvas.NodeSelected += (s, node) =>
            {
                if (node != null)
                {
                    lblInspector.Text = $"Node ID: {node.Id}\nTitle: {node.Title}\nRole: {node.Subtitle}\nCoordinates: ({node.X:0}, {node.Y:0})\nPorts: {node.Ports.Count}";
                }
                else
                {
                    lblInspector.Text = "No node selected. Click a node to view properties.";
                }
            };

            ResetDiagramContent();
        }

        private void ResetDiagramContent()
        {
            if (_diagramCanvas == null) return;
            _diagramCanvas.Nodes.Clear();
            _diagramCanvas.Connections.Clear();

            var nodeTank = new DiagramNode("tank1", "Buffer Tank TK-101", "Raw Material Feed", 40, 60, Color.FromRgb(59, 130, 246), "🛢");
            var nodePump = new DiagramNode("pump1", "Feed Pump P-201", "Centrifugal 45kW", 240, 60, Color.FromRgb(16, 185, 129), "⚙");
            var nodeValve = new DiagramNode("valve1", "Pneumatic Valve XV-301", "Linear Throttle", 440, 60, Color.FromRgb(245, 158, 11), "🚰");
            var nodeReactor = new DiagramNode("reactor1", "Batch Reactor RX-401", "Exothermic Mixing", 640, 60, Color.FromRgb(239, 68, 68), "⚡");
            var nodeSensor = new DiagramNode("sensor1", "Temp Sensor TE-501", "RTD Dual Pt100", 640, 190, Color.FromRgb(139, 92, 246), "📡");

            _diagramCanvas.Nodes.Add(nodeTank);
            _diagramCanvas.Nodes.Add(nodePump);
            _diagramCanvas.Nodes.Add(nodeValve);
            _diagramCanvas.Nodes.Add(nodeReactor);
            _diagramCanvas.Nodes.Add(nodeSensor);

            _diagramCanvas.Connections.Add(new DiagramConnection("tank1", "out", "pump1", "in", "Slurry Feed"));
            _diagramCanvas.Connections.Add(new DiagramConnection("pump1", "out", "valve1", "in", "14.5 Bar"));
            _diagramCanvas.Connections.Add(new DiagramConnection("valve1", "out", "reactor1", "in", "Rate: 85 L/min"));
            _diagramCanvas.Connections.Add(new DiagramConnection("reactor1", "out", "sensor1", "in", "Thermal feedback"));
        }

        private void BtnAddNode_Click(object sender, RoutedEventArgs e)
        {
            if (_diagramCanvas == null) return;
            int count = _diagramCanvas.Nodes.Count + 1;
            var newNode = new DiagramNode($"custom{count}", $"Station #{count}", "Sub-process Unit", 180 + (count * 20), 180, Color.FromRgb(14, 165, 233), "🔄");
            _diagramCanvas.Nodes.Add(newNode);
        }

        private void BtnResetDiagram_Click(object sender, RoutedEventArgs e)
        {
            ResetDiagramContent();
        }

        private string? _savedWpfDockLayout;

        private void BtnSaveDockLayout_Click(object sender, RoutedEventArgs e)
        {
            _savedWpfDockLayout = DemoDockManager.SaveLayoutToJson();
            ZToastNotification.Success(this, "Dock layout configuration saved to JSON.", 3000);
        }

        private void BtnRestoreDockLayout_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_savedWpfDockLayout))
            {
                DemoDockManager.RestoreLayoutFromJson(_savedWpfDockLayout);
                ZToastNotification.Success(this, "Dock layout restored from JSON configuration.", 3000);
            }
            else
            {
                ZToastNotification.Warning(this, "No saved layout state found. Please click 'Save Layout' first.", 3500);
            }
        }

        #endregion

        #region Real-Time Oscilloscope & Logic Analyzer Setup

        private void SetupSignalScope()
        {
            ComboScopeTimebase.ItemsSource = new[] { "1 ms/Div", "5 ms/Div", "10 ms/Div", "20 ms/Div", "50 ms/Div" };
            ComboScopeTimebase.SelectedIndex = 2; // 10 ms/Div

            DemoSignalScope.Channels.Clear();

            // Ch1: 50Hz Inverter Output Sine Wave (Yellow)
            var ch1 = new ScopeChannel(1, "CH1 (Inverter Phase A)", ScopeChannelType.Analog, 0xFFFACC15, 65536)
            {
                VoltsPerDiv = 1.0f,
                VerticalOffsetDiv = 1.2f,
                Unit = "V"
            };

            // Ch2: Spindle Bearing Piezo Vibration Sensor (Sky Blue)
            var ch2 = new ScopeChannel(2, "CH2 (Spindle Vibration)", ScopeChannelType.Analog, 0xFF38BDF8, 65536)
            {
                VoltsPerDiv = 1.0f,
                VerticalOffsetDiv = -1.0f,
                Unit = "g"
            };

            // Ch3: Optical Part Detection Sensor (Green logic)
            var ch3 = new ScopeChannel(3, "D0 (Optical Sensor)", ScopeChannelType.DigitalLogic, 0xFF4ADE80, 65536)
            {
                VerticalOffsetDiv = -2.6f
            };

            // Ch4: Rotary Encoder Phase A (Purple logic)
            var ch4 = new ScopeChannel(4, "D1 (Encoder Pulse)", ScopeChannelType.DigitalLogic, 0xFFA855F7, 65536)
            {
                VerticalOffsetDiv = -3.4f
            };

            // Pre-seed buffer data for immediate visual impact
            var rand = new Random(42);
            for (int i = 0; i < 2000; i++)
            {
                double a = i * 0.08;
                ch1.Buffer.Write((float)(Math.Sin(a) * 3.3 + (rand.NextDouble() - 0.5) * 0.15));
                ch2.Buffer.Write((float)(Math.Sin(a * 2.8) * 1.8 + Math.Cos(a * 6.5) * 0.6));
                ch3.Buffer.Write((i % 200 < 100) ? 1.0f : 0.0f);
                ch4.Buffer.Write((i % 40 < 20) ? 1.0f : 0.0f);
            }

            DemoSignalScope.Channels.Add(ch1);
            DemoSignalScope.Channels.Add(ch2);
            DemoSignalScope.Channels.Add(ch3);
            DemoSignalScope.Channels.Add(ch4);

            DemoSignalScope.Trigger.Mode = TriggerMode.Auto;
            DemoSignalScope.Trigger.ChannelId = 1;
            DemoSignalScope.Trigger.Threshold = 0.0f;
            DemoSignalScope.Trigger.Slope = TriggerSlope.RisingEdge;
        }

        private void ComboScopeTimebase_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DemoSignalScope == null || ComboScopeTimebase == null) return;
            double timeSec = ComboScopeTimebase.SelectedIndex switch
            {
                0 => 0.001,
                1 => 0.005,
                2 => 0.010,
                3 => 0.020,
                4 => 0.050,
                _ => 0.010
            };
            DemoSignalScope.TimePerDiv = timeSec;
        }

        private void BtnToggleScopeCursors_Click(object sender, RoutedEventArgs e)
        {
            DemoSignalScope.ShowCursors = !DemoSignalScope.ShowCursors;
        }

        private void BtnScopeHold_Click(object sender, RoutedEventArgs e)
        {
            _isScopePaused = !_isScopePaused;
            BtnScopeHold.Content = _isScopePaused ? "▶️ Resume" : "⏸️ Freeze";
        }

        #endregion

        #region OT Protocol & Hex Inspector Setup

        private void SetupHexInspector()
        {
            ComboHexPackets.ItemsSource = new[]
            {
                "Modbus TCP: Read Holding Regs (FC 03)",
                "Modbus TCP: Write Multiple Regs (FC 16)",
                "Siemens S7: Read Data Block DB1",
                "Industrial Binary Telemetry Log (512B)"
            };
            ComboHexPackets.SelectedIndex = 0;
            LoadHexPacket(0);
        }

        private void LoadHexPacket(int index)
        {
            byte[] packet;
            switch (index)
            {
                case 1: // Modbus TCP Write Multiple Registers
                    packet = new byte[]
                    {
                        0x00, 0x02,             // Transaction ID: 2
                        0x00, 0x00,             // Protocol ID: 0 (Modbus)
                        0x00, 0x0B,             // Length: 11 bytes following
                        0x01,                   // Unit ID: 1
                        0x10,                   // Function Code: 16 (0x10)
                        0x00, 0x01,             // Starting Address: 1
                        0x00, 0x02,             // Quantity of Registers: 2
                        0x04,                   // Byte Count: 4
                        0x01, 0x56, 0x02, 0x34  // Register Values: 0x0156, 0x0234
                    };
                    DemoHexInspector.SetBuffer(packet);
                    DemoHexInspector.Engine.Dissector.DissectModbusTcp(packet);
                    break;

                case 2: // Siemens S7 Protocol Header & COTP
                    packet = new byte[]
                    {
                        0x03, 0x00, 0x00, 0x1F, // TPKT Header (Version 3, Length 31)
                        0x02, 0xF0, 0x80,       // COTP Header
                        0x32, 0x01, 0x00, 0x00, // S7 Protocol ID 0x32, ROSCTR (Job 1)
                        0x00, 0x01, 0x00, 0x0E, // Redundancy ID, Parameter Length 14
                        0x00, 0x00,             // Data Length 0
                        0x04, 0x01, 0x12, 0x0A, // Function: Read Var (0x04), Item Count: 1
                        0x10, 0x02, 0x00, 0x04, // Transport size: BYTE, Length: 4
                        0x00, 0x01, 0x84, 0x00, // DB Number: 1, Area: DB (0x84)
                        0x00, 0x00              // Start Address: 0
                    };
                    DemoHexInspector.SetBuffer(packet);
                    DemoHexInspector.Engine.Dissector.Segments.Clear();
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(0, 4, "TPKT Header", 0xFF3B82F6));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(4, 3, "COTP Layer", 0xFF6366F1));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(7, 10, "S7 Header", 0xFFF59E0B));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(17, packet.Length - 17, "S7 Request Item", 0xFF10B981));
                    break;

                case 3: // 512B Industrial Telemetry Buffer
                    packet = new byte[512];
                    var rand = new Random(101);
                    rand.NextBytes(packet);
                    DemoHexInspector.SetBuffer(packet);
                    DemoHexInspector.Engine.Dissector.Segments.Clear();
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(0, 16, "Sync Header", 0xFF3B82F6));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(16, 64, "Calibration Table", 0xFFF59E0B));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(80, 416, "Sensor Ring Buffer", 0xFF10B981));
                    DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(496, 16, "CRC / Checksum Block", 0xFFEF4444));
                    break;

                default: // Modbus TCP Read Holding Registers (FC 03)
                    packet = new byte[]
                    {
                        0x00, 0x01,             // Transaction ID: 1
                        0x00, 0x00,             // Protocol ID: 0
                        0x00, 0x06,             // Length: 6
                        0x01,                   // Unit ID: 1
                        0x03,                   // Function Code: 3
                        0x00, 0x6B,             // Start Register: 107
                        0x00, 0x03              // Register Count: 3
                    };
                    DemoHexInspector.SetBuffer(packet);
                    DemoHexInspector.Engine.Dissector.DissectModbusTcp(packet);
                    break;
            }
        }

        private void ComboHexPackets_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DemoHexInspector == null || ComboHexPackets == null) return;
            LoadHexPacket(ComboHexPackets.SelectedIndex);
        }

        private void BtnRandomizePacket_Click(object sender, RoutedEventArgs e)
        {
            byte[] randBuf = new byte[128];
            new Random().NextBytes(randBuf);
            DemoHexInspector.SetBuffer(randBuf);
            DemoHexInspector.Engine.Dissector.Segments.Clear();
            DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(0, 8, "Frame Header", 0xFF3B82F6));
            DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(8, 116, "Payload", 0xFF10B981));
            DemoHexInspector.Engine.Dissector.Segments.Add(new HexByteSegment(124, 4, "CRC32", 0xFFEF4444));
        }

        #endregion

        #region State Machine & Pulse Executor Setup

        private void SetupStateExecutor()
        {
            var sm = DemoStateExecutor.Engine;
            sm.Nodes.Clear();
            sm.Transitions.Clear();

            // Packaging Line Sequence States:
            // IDLE -> INFEED -> HEAT_SEAL -> VACUUM_PUMP -> INSPECT -> DISPATCH -> IDLE
            var sIdle = new MachineStateNode("idle", "1. IDLE", 80, 160, 0xFF64748B, duration: 2.0);
            var sInfeed = new MachineStateNode("infeed", "2. INFEED", 240, 70, 0xFF3B82F6, duration: 3.0);
            var sSeal = new MachineStateNode("seal", "3. HEAT SEAL", 440, 70, 0xFFF59E0B, duration: 2.5);
            var sVacuum = new MachineStateNode("vacuum", "4. VACUUM", 640, 70, 0xFFA855F7, duration: 3.5);
            var sInspect = new MachineStateNode("inspect", "5. QC INSPECT", 640, 250, 0xFF06B6D4, duration: 2.0);
            var sPass = new MachineStateNode("pass", "6. DISPATCH", 380, 250, 0xFF10B981, duration: 2.5);

            sm.Nodes.Add(sIdle);
            sm.Nodes.Add(sInfeed);
            sm.Nodes.Add(sSeal);
            sm.Nodes.Add(sVacuum);
            sm.Nodes.Add(sInspect);
            sm.Nodes.Add(sPass);

            sm.Transitions.Add(new StateTransitionEdge("t1", "idle", "infeed", "Sensor: Tray Ready"));
            sm.Transitions.Add(new StateTransitionEdge("t2", "infeed", "seal", "Pusher Limit Sw"));
            sm.Transitions.Add(new StateTransitionEdge("t3", "seal", "vacuum", "Temp > 185°C"));
            sm.Transitions.Add(new StateTransitionEdge("t4", "vacuum", "inspect", "Press < -0.8 Bar"));
            sm.Transitions.Add(new StateTransitionEdge("t5", "inspect", "pass", "Camera: OK 99.8%"));
            sm.Transitions.Add(new StateTransitionEdge("t6", "pass", "idle", "Belt Clear"));

            sm.SetInitialState("idle");
        }

        private void BtnStateStep_Click(object sender, RoutedEventArgs e)
        {
            var sm = DemoStateExecutor.Engine;
            var edge = sm.Transitions.Find(t => t.SourceId == sm.ActiveStateId);
            if (edge != null)
            {
                sm.TriggerTransition(edge.TargetId);
            }
        }

        private void BtnStatePause_Click(object sender, RoutedEventArgs e)
        {
            DemoStateExecutor.IsAnimating = !DemoStateExecutor.IsAnimating;
            BtnStatePause.Content = DemoStateExecutor.IsAnimating ? "⏸️ Pause" : "▶️ Resume";
        }

        private void BtnStateReset_Click(object sender, RoutedEventArgs e)
        {
            DemoStateExecutor.Engine.SetInitialState("idle");
        }

        #endregion

    }
}
