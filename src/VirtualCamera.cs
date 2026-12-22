using System;
using System.IO.MemoryMappedFiles;
using System.Threading;

// Windows OBS shared-memory ABI, NV12, 640 x 480 at 30 Hz.
// See plugins/win-dshow/shared-memory-queue.c in OBS Studio 33.
sealed class VirtualCamera : IDisposable
{
    const int Pixels = 640 * 480, Slot = Pixels * 3 / 2 + 32;
    readonly byte[] nv = new byte[Pixels * 3 / 2];
    readonly MemoryMappedFile map;
    readonly MemoryMappedViewAccessor view;
    int sequence;

    internal VirtualCamera(string name)
    {
        map = MemoryMappedFile.CreateNew(name, 96 + 3 * Slot);
        try {
            view = map.CreateViewAccessor();
            for (int i = 0; i < 3; i++) view.Write(12 + i * 4, 96 + i * Slot);
            view.Write(28, 640);
            view.Write(32, 480);
            view.Write(40, 333333L);
            view.Write(8, 1);
        } catch { map.Dispose(); throw; }
    }

    internal void Send(int[] rgb, long nanoseconds)
    {
        int uv = Pixels;
        for (int i = 0; i < Pixels; i++) {
            int pixel = rgb[i], b = pixel & 255, g = (pixel >> 8) & 255, r = (pixel >> 16) & 255;
            nv[i] = (byte)(16 + ((66*r + 129*g + 25*b + 128) >> 8));
            if ((i & 1) == 0 && (i / 640 & 1) == 0) {
                nv[uv++] = (byte)(128 + ((-38*r - 74*g + 112*b + 128) >> 8));
                nv[uv++] = (byte)(128 + ((112*r - 94*g - 18*b + 128) >> 8));
            }
        }
        int slot = 96 + (++sequence % 3) * Slot;
        view.Write(0, sequence);
        view.Write(slot, nanoseconds);
        view.WriteArray(slot + 32, nv, 0, nv.Length);
        Thread.MemoryBarrier();
        view.Write(4, sequence);
        view.Write(8, 2);
    }

    public void Dispose()
    {
        view.Write(8, 3);
        view.Dispose();
        map.Dispose();
    }
}
