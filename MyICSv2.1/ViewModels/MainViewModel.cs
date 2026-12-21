using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyICSv2._1.Models;
using MyICSv2._1.Data;
using MyICSv2._1.Views;
using MyICSv2._1.Migrations;
using System.Dynamic;
using Avalonia.Controls;
using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Net.Sockets;
using System.ComponentModel;
using System.Security.Cryptography.X509Certificates;
using Avalonia.Media;

namespace MyICSv2._1.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public ObservableCollection<Device> Devices { get; } = new ObservableCollection<Device>();
    public ObservableCollection<IndustryProcess> Processes { get; } = new ObservableCollection<IndustryProcess>();
    public ObservableCollection<Device> SelectedProcessDevices { get; } = new ObservableCollection<Device>();
    //public ObservableCollection<Device> SelectedDevices { get; } = new ObservableCollection<Device>();

    public IDbContextFactory<AppDbContext> _dbFactory;

    //Process Repository specific code BEGIN
    private readonly ProcessRepository _processRepository = new ProcessRepository(App.Services.GetRequiredService<AppDbContext>());

    [ObservableProperty]
    public IndustryProcess? selectedProcess;

    [ObservableProperty]
    public Device? selectedDevice;


    //Process Repository specific code END

    public MainViewModel()
    {
        _dbFactory = App.Services.GetRequiredService<IDbContextFactory<AppDbContext>>();
        _ = LoadProcessesAsync();

    }

    public async Task LoadItemsAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var DeviceItems = await db.Devices.AsNoTracking().OrderBy(d => d.DeviceName).ToListAsync();
        var ProcessItems = await db.Processes.AsNoTracking().OrderBy(p => p.ProcessId).ToListAsync();

        Devices.Clear();
        foreach (var item in DeviceItems)
            Devices.Add(item);

        Processes.Clear();
        foreach (var item in ProcessItems)
            Processes.Add(item);
    }

    public async Task AddDeviceAsync(Device device, string processId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var process = await db.Processes.FirstAsync(p => p.ProcessId == processId);
        process.Devices.Add(device);
        await db.SaveChangesAsync();

        //db.Devices.Add(device);
        //await db.SaveChangesAsync();
        Devices.Add(device);

        if (SelectedProcess?.ProcessId == processId)
        {
            SelectedProcessDevices.Add(device);
        }
    }

    public async Task<bool> RemoveDeviceAsync(Device device)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var rows = await db.Devices.Where(d => d.DeviceId == device.DeviceId).ExecuteDeleteAsync();
        if (rows > 0)
        {
            Devices.Remove(device);
            return true;
        }

        return false;
    }
    
    public async Task AddProcessAsync(IndustryProcess process)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        db.Processes.Add(process);
        await db.SaveChangesAsync();
        Processes.Add(process);
    }

    public async Task<bool> RemoveProcessAsync(IndustryProcess process)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var rows = await db.Processes.Where(p => p.ProcessId == process.ProcessId).ExecuteDeleteAsync();
        if (rows > 0)
        {
            Processes.Remove(process);
            return true;
        }
        return false;
    }

    private async Task LoadProcessesAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var processes = await db.Processes.AsNoTracking().OrderBy(p => p.ProcessId).ToListAsync();

        // Update the ObservableCollection on the UI thread so bindings refresh correctly
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            Processes.Clear();
            foreach (var process in processes)
            {
                Processes.Add(process);
            }
        });
    }

    partial void OnSelectedProcessChanged(IndustryProcess? value)
    {
        System.Diagnostics.Debug.WriteLine($"Selected: {value?.ProcessId ?? "null"}");
        _ = LoadSelectedProcessDevicesAsync(value);
    }

    partial void OnSelectedDeviceChanged(Device? value)
    {
        System.Diagnostics.Debug.WriteLine($"Selected: {value?.DeviceName ?? "null"}");
        if (value != null)
            value.DeviceStatus = "Selected";
        //_ = LoadSelectedDevice(value);
    }

    public async Task LoadSelectedProcessDevicesAsync(IndustryProcess? process)
    {
        if (process == null)
        {
            
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => SelectedProcessDevices.Clear());
            return;
        }

        await using var db = await _dbFactory.CreateDbContextAsync();
        var devices = await db.Processes
                              .Where(p => p.ProcessId == process.ProcessId)
                              .SelectMany(p => p.Devices)
                              .AsNoTracking()
                              .ToListAsync();

        System.Diagnostics.Debug.WriteLine($"Devices found: {devices.Count}");        
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            SelectedProcessDevices.Clear();
            foreach (var d in devices)
            {
                SelectedProcessDevices.Add(d);
            }

            System.Diagnostics.Debug.WriteLine($"Selected Process Devices: {SelectedProcessDevices.Count}");

            var dbPath = MyICSv2._1.App.DbPath ?? "(unknown db path)";                                   
        });
    }

    public async Task UpdateReading(Device processDevice, string output)
    {
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            processDevice.ReadingType = output; // Notify UI of the change
        });
    }    

    //CURRENTLY WORKING THIS METHOD TO ATTEMPT ON UPDATING THE DEVICE STATUS ALARM
    public async Task UpdateDeviceStatus(Device processDevice)
    {
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            if(processDevice.DeviceConnectionHandler.AlarmStatus == true)
            {
                processDevice.DeviceStatus = "Alarm";
            }
            else
            {
                processDevice.DeviceStatus = "Operational";
            }
        });
    }

    //public void TripAlarm(IndustryProcess process, Device device)
    //{
    //    if (process == null) return;
    //    //IsAlarm = true;
    //    //ProcessStatus = "Alarm";
    //    //ProcessReport = $"Alarm tripped by device {device.DeviceName} ({device.DeviceAddressIPv4})";

    //    foreach (Device d in process.Devices)
    //    {
    //        if (d.DeviceAddressIPv4 == device.DeviceAddressIPv4)
    //        {
    //            process.IsAlarm = true;
    //            process.ProcessStatus = "Alarm";
    //            process.ProcessReport = $"Alarm: {d.DeviceName}";
    //        }
    //    }
    //}
}
