using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using MyICSv2._1.Models;
using MyICSv2._1.Data;
using MyICSv2._1.ViewModels;
using MyICSv2._1.Migrations;
using Avalonia.Media;

namespace MyICSv2._1.Views;

public partial class MainWindow : Window
{
    private IDbContextFactory<AppDbContext> _dbContextFactory;
    private MainViewModel ViewModel => (MainViewModel)DataContext;
    public MainWindow()
    {        
        InitializeComponent();

        Loaded += async (_, _) =>
        {
            InputListBox1.ItemsSource = ViewModel.Processes;

            _dbContextFactory = ViewModel._dbFactory;
            await ViewModel.LoadItemsAsync();
        };        
    }    

    //Add new process EventHandler
    private async void OnClick_AddProcess(object? sender, RoutedEventArgs e)
    {
        var dialog = new AddProcessWindow();
        var result = await dialog.ShowDialog<IndustryProcess?>(this);

        if (result is not null)
            await ViewModel.AddProcessAsync(result);
    }

    //Remove process EventHandler
    private async void OnClick_RemoveProcess(object? sender, RoutedEventArgs e)
    {
        if (InputListBox1.SelectedItem is not IndustryProcess selectedItem)
            return;

        await ViewModel.RemoveProcessAsync(selectedItem);
    }

    //Add device to a process EventHandler
    private async void OnClick_AddDevice(object? sender, RoutedEventArgs e)
    {
        //if (ViewModel.SelectedProcess is null) { return; }

        var dialog = new AddDeviceWindow();
        var result = await dialog.ShowDialog<Device?>(this);

        if (result is not null && dialog.SelectedProcessId is not null)
        {
            await ViewModel.AddDeviceAsync(result, dialog.SelectedProcessId);
        }
    }

    //Remove a device from a process EventHandler
    private async void OnClick_RemoveDevice(object? sender, RoutedEventArgs e)
    {
        if (InputListBoxDevices.SelectedItem is not Device selectedItem)
            return;

        await ViewModel.RemoveDeviceAsync(selectedItem);
    }

    private async void OnClick_SelectProcess(object? sender, RoutedEventArgs e)
    {
        if (InputListBox1.SelectedItem is not IndustryProcess selectedProcess)
            return;

        // Load devices for the selected process
        await ViewModel.LoadSelectedProcessDevicesAsync(selectedProcess);
    }

    //EXPERIMENTATION (08 NOV 2026)
    private async void OnClick_SelectDevice(object? sender, RoutedEventArgs e)
    {
        if (InputListBoxDevices.SelectedItem is not Device selectedDevice)
        {
            System.Diagnostics.Debug.WriteLine("No device selected.");
            return;
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"Functionality not working");
        }

        // Store the selected device for connection handling        
        //await ViewModel.LoadSelectedDevice(selectedDevice);
        System.Diagnostics.Debug.WriteLine($"Selected Device: {selectedDevice.DeviceName}");
        selectedDevice.DeviceStatus = "Selected"; // Update this model proptery to be a boolean value later
    }
    private void OnClickConnect(object? sender, RoutedEventArgs e)
    {
        var vm = ViewModel;
        var currentDevice = vm.SelectedDevice;

        if (currentDevice is null)
        {
            System.Diagnostics.Debug.WriteLine("No device selected for connection.");
            return;
        }

        currentDevice.DeviceConnectionHandler = new ConnectionHandler(currentDevice, (dev, text) => _ = vm.UpdateReading(dev, text), (dev) => _ = vm.UpdateDeviceStatus(dev));        
        currentDevice.DeviceConnectionHandler.TcpConnection(currentDevice.DeviceAddressIPv4.ToString(), int.Parse(currentDevice.SubProcess));
    }
}