// SPDX-License-Identifier: GPL-3.0-or-later
using Kopru.Core.Input;

namespace Kopru.Core.Bridge;

// Tells real use of the controller from the noise in its input body: the counter, timestamps, gyro and accelerometer
// change in every report, and resting sticks wobble by a few steps. Compared: sticks (body 0-3, with a tolerance),
// triggers (4-5) and buttons (7-9).
public static class InputActivity
{
	public const int Size = 10;

	public const int StickTolerance = 12;

	// An intentional touch or swipe can take feedback back without a physical click.
	// Remember each contact across the switch so a resting finger, jitter or a lift cannot.
	internal struct FeedbackTouches
	{
		private TouchPoint first, second;
		private bool initialized;
		private const int Travel = 12;

		public bool Update(ReadOnlySpan<byte> body)
		{
			if (body.Length < DesktopMode.MinBodySize)
			{
				return false;
			}
			bool moved = Track(ref first, TouchPoint.Parse(body[DesktopMode.Touch1..]));
			moved |= Track(ref second, TouchPoint.Parse(body[DesktopMode.Touch2..]));
			bool active = initialized && moved;
			initialized = true;
			return active;
		}

		private static bool Track(ref TouchPoint anchor, TouchPoint point)
		{
			if (!point.Active || !anchor.Active || point.Id != anchor.Id ||
				Math.Abs(point.X - anchor.X) >= Travel || Math.Abs(point.Y - anchor.Y) >= Travel)
			{
				anchor = point;
				return point.Active;
			}
			return false;
		}
	}

	// For feedback switching, a held control counts, returning it to rest does not. Ignore
	// motion sensors, the reserved button bit, small stick drift and resting trigger noise.
	internal static bool Engaged(ReadOnlySpan<byte> body)
	{
		if (body.Length < Size)
		{
			return false;
		}
		for (int i = 0; i < 4; i++)
		{
			if (Math.Abs(body[i] - 128) > StickTolerance)
			{
				return true;
			}
		}
		return body[4] > 3 || body[5] > 3 || body[7] != 0x08 || body[8] != 0 || (body[9] & 0xF7) != 0;
	}

	// Compares the body with the last remembered one and remembers it when it changed.
	public static bool Changed(byte[] remembered, ReadOnlySpan<byte> body)
	{
		if (body.Length < Size)
		{
			return false;
		}
		bool changed = false;
		for (int i = 0; i < 4; i++)
		{
			changed |= Math.Abs(body[i] - remembered[i]) > StickTolerance;
		}
		changed |= body[4] != remembered[4] || body[5] != remembered[5];
		changed |= body[7] != remembered[7] || body[8] != remembered[8] || body[9] != remembered[9];
		if (changed)
		{
			body[..Size].CopyTo(remembered);
		}
		return changed;
	}
}
