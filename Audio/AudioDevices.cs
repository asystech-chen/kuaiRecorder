using System;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

namespace AsysMic
{
    internal sealed class DeviceChoice
    {
        public string Id = "";
        public string RawName = "";
        public bool IsDefault;

        public string DisplayName
        {
            get { return IsDefault ? RawName + Loc.T("（默认）") : RawName; }
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    internal static class AudioDevices
    {
        public static List<DeviceChoice> GetInputs()
        {
            return Enumerate(DataFlow.Capture);
        }

        public static List<DeviceChoice> GetOutputs()
        {
            return Enumerate(DataFlow.Render);
        }

        public static MMDevice ResolveInput(string id, string name)
        {
            return Resolve(DataFlow.Capture, id, name);
        }

        public static MMDevice ResolveOutput(string id, string name)
        {
            return Resolve(DataFlow.Render, id, name);
        }

        private static List<DeviceChoice> Enumerate(DataFlow flow)
        {
            List<DeviceChoice> result = new List<DeviceChoice>();
            try
            {
                MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
                string defaultId = null;
                try
                {
                    MMDevice def = enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
                    defaultId = def.ID;
                }
                catch
                {
                    // 没有默认设备。
                }

                foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
                {
                    DeviceChoice choice = new DeviceChoice();
                    choice.Id = device.ID;
                    choice.RawName = device.FriendlyName;
                    choice.IsDefault = defaultId != null && choice.Id == defaultId;
                    result.Add(choice);
                }
            }
            catch
            {
                // 设备枚举失败时返回空列表。
            }

            result.Sort(delegate(DeviceChoice a, DeviceChoice b)
            {
                if (a.IsDefault != b.IsDefault)
                {
                    return a.IsDefault ? -1 : 1;
                }
                return string.Compare(a.RawName, b.RawName, StringComparison.CurrentCultureIgnoreCase);
            });
            return result;
        }

        private static MMDevice Resolve(DataFlow flow, string id, string name)
        {
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            try
            {
                foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
                {
                    if (!string.IsNullOrEmpty(id) && device.ID == id)
                    {
                        return device;
                    }
                }
                if (!string.IsNullOrEmpty(name))
                {
                    foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
                    {
                        if (device.FriendlyName == name)
                        {
                            return device;
                        }
                    }
                }
                return enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia);
            }
            catch (Exception ex)
            {
                string message = flow == DataFlow.Capture
                    ? Loc.T("没有找到可用的麦克风设备")
                    : Loc.T("没有找到可用的系统声音输出设备");
                throw new InvalidOperationException(message, ex);
            }
        }
    }
}
