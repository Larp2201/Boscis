package com.boscis.rec;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.media.Image;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.media.MediaMuxer;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import android.util.Log;
import java.io.OutputStream;
import java.nio.ByteBuffer;
import java.util.ArrayList;
import java.util.concurrent.LinkedBlockingQueue;

/** The lab's camera on a Quest: pictures and sound go in, an MP4 in the headset's own gallery comes out (Movies/Boscis). Everything heavy happens on a thread of its own. */
public final class PeelRecorder implements Runnable {
    private static final class Bit { byte[] nv12; short[] pcm; long us; boolean end; }
    private static final class Held { int track; ByteBuffer data; MediaCodec.BufferInfo info; }

    private final LinkedBlockingQueue<Bit> queue = new LinkedBlockingQueue<Bit>();
    private final ArrayList<Held> early = new ArrayList<Held>();
    private final Context ctx;
    private final int w, h, channels, rate;
    private MediaCodec video, audio;
    private MediaMuxer mux;
    private ParcelFileDescriptor file;
    private Uri uri;
    private int videoTrack = -1, audioTrack = -1;
    private boolean rolling;
    private volatile String error = "";
    private volatile boolean done;
    private volatile int frames;

    /** Sound: rate 0 = none. */
    public PeelRecorder(Context ctx, String name, int w, int h, int fps, int bits, int rate, int channels) throws Exception {
        this.ctx = ctx.getApplicationContext();
        this.w = w; this.h = h; this.rate = rate; this.channels = channels;
        ContentValues v = new ContentValues();
        v.put(MediaStore.MediaColumns.DISPLAY_NAME, name + ".mp4");
        v.put(MediaStore.MediaColumns.MIME_TYPE, "video/mp4");
        v.put(MediaStore.MediaColumns.RELATIVE_PATH, "Movies/Boscis");
        v.put(MediaStore.MediaColumns.IS_PENDING, 1);
        uri = this.ctx.getContentResolver().insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, v);
        if (uri == null) throw new Exception("no place to save");
        try {
            file = this.ctx.getContentResolver().openFileDescriptor(uri, "rw");
            mux = new MediaMuxer(file.getFileDescriptor(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);
            MediaFormat f = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, w, h);
            f.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatYUV420Flexible);
            f.setInteger(MediaFormat.KEY_BIT_RATE, bits);
            f.setInteger(MediaFormat.KEY_FRAME_RATE, fps);
            f.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);
            f.setInteger(MediaFormat.KEY_COLOR_STANDARD, MediaFormat.COLOR_STANDARD_BT709);
            f.setInteger(MediaFormat.KEY_COLOR_RANGE, MediaFormat.COLOR_RANGE_LIMITED);
            f.setInteger(MediaFormat.KEY_COLOR_TRANSFER, MediaFormat.COLOR_TRANSFER_SDR_VIDEO);
            video = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
            video.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            video.start();
            if (rate > 0) {
                MediaFormat s = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, rate, channels);
                s.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
                s.setInteger(MediaFormat.KEY_BIT_RATE, 128000);
                s.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 65536);
                audio = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
                audio.configure(s, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
                audio.start();
            }
        } catch (Exception e) { tidy(false); throw e; }
        Thread t = new Thread(this, "PeelRecorder");
        t.setPriority(Thread.NORM_PRIORITY - 1);
        t.start();
    }

    /** One picture: h rows of brightness, then h/2 rows of colour (U and V taking turns), top row first. */
    public void frame(byte[] nv12, long us) {
        if (queue.size() > 24) return; // it can't keep up: rather miss a picture than run out of memory
        Bit b = new Bit(); b.nv12 = nv12; b.us = us; queue.add(b);
    }
    public void sound(short[] pcm, long us) { Bit b = new Bit(); b.pcm = pcm; b.us = us; queue.add(b); }
    public void stop() { Bit b = new Bit(); b.end = true; queue.add(b); }
    public boolean isDone() { return done; }
    public int count() { return frames; }
    /** Empty: everything's fine. */
    public String problem() { return error; }

    @Override public void run() {
        boolean good = false;
        try {
            long last = -1, heard = -1;
            for (;;) {
                Bit b = queue.take();
                if (b.end) break;
                if (b.nv12 != null) {
                    if (b.us <= last) continue;
                    int i = room(video);
                    if (i < 0) continue;
                    fill(video.getInputImage(i), b.nv12);
                    video.queueInputBuffer(i, 0, w * h * 3 / 2, b.us, 0);
                    last = b.us; frames++;
                } else if (audio != null) {
                    int at = 0;
                    while (at < b.pcm.length) {
                        int i = room(audio);
                        if (i < 0) break;
                        ByteBuffer to = audio.getInputBuffer(i);
                        to.clear();
                        int n = Math.min(b.pcm.length - at, to.remaining() / 2);
                        to.order(java.nio.ByteOrder.nativeOrder()).asShortBuffer().put(b.pcm, at, n);
                        long us = Math.max(heard + 1, b.us + at / channels * 1000000L / rate);
                        audio.queueInputBuffer(i, 0, n * 2, us, 0);
                        heard = us; at += n;
                    }
                }
                drain(false);
            }
            for (MediaCodec c : new MediaCodec[] { video, audio }) {
                if (c == null) continue;
                int i = room(c);
                if (i >= 0) c.queueInputBuffer(i, 0, 0, Math.max(last, heard) + 1000, MediaCodec.BUFFER_FLAG_END_OF_STREAM);
            }
            drain(true);
            good = rolling && frames > 0;
        } catch (Throwable e) { error = String.valueOf(e); Log.e("Boscis", "recording", e); }
        tidy(good);
        done = true;
    }

    private int room(MediaCodec c) throws Exception {
        for (int tries = 0; tries < 50; tries++) { int i = c.dequeueInputBuffer(4000); if (i >= 0) return i; drain(false); }
        return -1;
    }

    private void fill(Image to, byte[] from) {
        Image.Plane[] p = to.getPlanes();
        copy(p[0], from, 0, 1, w, h);
        copy(p[1], from, w * h, 2, w / 2, h / 2);
        copy(p[2], from, w * h + 1, 2, w / 2, h / 2);
    }

    private final byte[] row = new byte[8192];
    private void copy(Image.Plane p, byte[] from, int start, int step, int wide, int high) {
        ByteBuffer to = p.getBuffer();
        int rows = p.getRowStride(), dots = p.getPixelStride(), across = wide * step;
        for (int y = 0; y < high; y++) {
            int at = start + y * across;
            if (dots == 1 && step == 1) { to.position(y * rows); to.put(from, at, wide); continue; }
            // U and V share their rows on most phones: read what's there, put ours in between.
            int len = (wide - 1) * dots + 1;
            to.position(y * rows); to.get(row, 0, len);
            for (int x = 0; x < wide; x++) row[x * dots] = from[at + x * step];
            to.position(y * rows); to.put(row, 0, len);
        }
    }

    private void drain(boolean all) throws Exception {
        boolean v = video != null, a = audio != null;
        for (int quiet = 0; (v || a) && quiet < (all ? 200 : 1);) {
            int before = quiet;
            if (v) { int r = pull(video, true, all); if (r == 2) v = false; if (r == 0) quiet++; }
            if (a) { int r = pull(audio, false, all); if (r == 2) a = false; if (r == 0 && quiet == before) quiet++; }
        }
    }

    /** 0: nothing there, 1: something came out, 2: that was the last bit. */
    private int pull(MediaCodec c, boolean isVideo, boolean wait) throws Exception {
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        int i = c.dequeueOutputBuffer(info, wait ? 5000 : 0);
        if (i == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
            if (isVideo) videoTrack = mux.addTrack(c.getOutputFormat()); else audioTrack = mux.addTrack(c.getOutputFormat());
            if (videoTrack >= 0 && (audio == null || audioTrack >= 0)) {
                mux.start();
                rolling = true;
                for (Held x : early) mux.writeSampleData(x.track == 0 ? videoTrack : audioTrack, x.data, x.info);
                early.clear();
            }
            return 1;
        }
        if (i < 0) return 0;
        ByteBuffer b = c.getOutputBuffer(i);
        boolean end = (info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0;
        if (b != null && info.size > 0 && (info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) == 0) {
            b.position(info.offset); b.limit(info.offset + info.size);
            if (rolling) mux.writeSampleData(isVideo ? videoTrack : audioTrack, b, info);
            else {
                Held x = new Held(); x.track = isVideo ? 0 : 1; x.data = ByteBuffer.allocateDirect(info.size); x.data.put(b); x.data.flip();
                x.info = new MediaCodec.BufferInfo(); x.info.set(0, info.size, info.presentationTimeUs, info.flags); early.add(x);
            }
        }
        c.releaseOutputBuffer(i, false);
        return end ? 2 : 1;
    }

    private void tidy(boolean keep) {
        for (MediaCodec c : new MediaCodec[] { video, audio }) { if (c == null) continue; try { c.stop(); } catch (Throwable e) { } try { c.release(); } catch (Throwable e) { } }
        video = audio = null;
        if (mux != null) { try { if (rolling) mux.stop(); } catch (Throwable e) { keep = false; error = String.valueOf(e); } try { mux.release(); } catch (Throwable e) { } mux = null; }
        try { if (file != null) file.close(); } catch (Throwable e) { }
        ContentResolver r = ctx.getContentResolver();
        try {
            if (keep) { ContentValues v = new ContentValues(); v.put(MediaStore.MediaColumns.IS_PENDING, 0); r.update(uri, v, null, null); }
            else if (uri != null) { r.delete(uri, null, null); if (error.length() == 0) error = "nothing was recorded"; }
        } catch (Throwable e) { error = String.valueOf(e); }
    }

    /** A picture for the gallery (Pictures/Boscis). Empty: saved. */
    public static String picture(Context ctx, String name, byte[] jpg) {
        try {
            ContentValues v = new ContentValues();
            v.put(MediaStore.MediaColumns.DISPLAY_NAME, name + ".jpg");
            v.put(MediaStore.MediaColumns.MIME_TYPE, "image/jpeg");
            v.put(MediaStore.MediaColumns.RELATIVE_PATH, "Pictures/Boscis");
            Uri u = ctx.getContentResolver().insert(MediaStore.Images.Media.EXTERNAL_CONTENT_URI, v);
            if (u == null) return "no place to save";
            OutputStream o = ctx.getContentResolver().openOutputStream(u);
            o.write(jpg);
            o.close();
            return "";
        } catch (Throwable e) { return String.valueOf(e); }
    }
}
