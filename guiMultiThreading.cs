using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using System.Collections;
using System.Threading;

class launcherForm : Form{

    Label directions;
    Label primeNumberLabel;
    Label stopwatchLabel;
    Button primesLauncher;
    Button stopwatchLauncher;

    public launcherForm (){
            // set the form's title
            Text = "Threaded Tasks";

            // set the form's Style properties
            ClientSize = new System.Drawing.Size (350, 140);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            // initialize the control buttons and their labels
            directions          = new Label();
            primeNumberLabel    = new Label();
            primesLauncher      = new Button();
            stopwatchLabel      = new Label();
            stopwatchLauncher   = new Button();

            // configure directions label
            directions.Location = new Point (70, 20);
            directions.Size = new Size (220, 16);
            directions.Text = "Choose which threaded process to launch";

            // configure prime launcher label
            primeNumberLabel.Location = new Point (39, 64);
            primeNumberLabel.Size = new Size (144, 16);
            primeNumberLabel.Text = "Count prime numbers";

            // configure the prime launcher button
            primesLauncher.Location = new Point (39, 88);
            primesLauncher.Size = new Size (104, 32);
            primesLauncher.Text = "Launch";
            primesLauncher.TabIndex = 1;
            primesLauncher.Click += new EventHandler (primeLaunch);

            // configure clock launcher label
            stopwatchLabel.Location = new Point (217, 64);
            stopwatchLabel.Size = new Size (144, 16);
            stopwatchLabel.Text = "Show live clock";

            // configure the clock launcher button
            stopwatchLauncher.Location = new Point (207, 88);
            stopwatchLauncher.Size = new Size (104, 32);
            stopwatchLauncher.Text = "Launch";
            stopwatchLauncher.TabIndex = 1;
            stopwatchLauncher.Click += new EventHandler (clockLaunch);

            // add the buttons to the form
            Controls.Add (directions);
            Controls.Add (primeNumberLabel);
            Controls.Add (primesLauncher);
            Controls.Add (stopwatchLabel);
            Controls.Add (stopwatchLauncher);
        }

    // allows child window to set launcher button to enabled
    public void primeLauncherButton(bool status){
        primesLauncher.Enabled = true;
    }

    // allows child window to set launcher button to enabled
    public void stopwatchLauncherButton(bool status){
        stopwatchLauncher.Enabled = true;
    }

    void primeLaunch(object sender, EventArgs e){
        primeForm primeApp;
        primeApp = new primeForm(this);
        primesLauncher.Enabled = false;
        primeApp.Show();
    }

    void clockLaunch(object sender, EventArgs e){
        stopwatchForm stopwatchApp;
        stopwatchApp = new stopwatchForm(this);
        stopwatchLauncher.Enabled = false;
        stopwatchApp.Show();
    }

    static void Main (){
        Application.Run (new launcherForm ());
    }
}

class stopwatchForm : Form{
    Label stopwatchLabel;
    TextBox elapsedTimeOutput;
    Button start;
    Button pause;
    Button stop;
    launcherForm callback;
    bool pauseStatus, stopLoop;
    Thread stopwatchThread;
    string[] pauseResume;
    private static Semaphore stopwatchSuspend;
    DateTime startTime;
    TimeSpan offset, elapsed;

    public stopwatchForm (launcherForm parent){
        // assign the callback window to the parent and set initial states
        callback = parent;
        pauseStatus = false;
        stopLoop = false;
        pauseResume = new string[2]{"Pause", "Resume"};
        stopwatchSuspend = new Semaphore(1, 1);

        // set the form's style properties
        Text = "Stopwatch";
        ClientSize = new System.Drawing.Size(300, 130);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        // stopwatch label
        stopwatchLabel = new Label();
        stopwatchLabel.Location = new Point(75, 15);
        stopwatchLabel.Size = new Size(150, 15);
        stopwatchLabel.Text = "Stopwatch Elapsed Time";

        // configure stopwatch output textbox
        elapsedTimeOutput = new TextBox();
        elapsedTimeOutput.Location = new Point (50, 40);
        elapsedTimeOutput.Size = new Size(200, 20);
        elapsedTimeOutput.Name = "Elapsed Time";
        elapsedTimeOutput.ReadOnly = true;

        // configure start button
        start = new Button();
        start.Location = new Point(30, 75);
        start.Size = new Size(60, 30);
        start.Text = "Start";
        start.Click += new EventHandler(startHandler);

        // configure the pause button
        pause = new Button();
        pause.Location = new Point(120, 75);
        pause.Size = new Size(60, 30);
        pause.Enabled = false;
        pause.Text = pauseResume[0];
        pause.Click += new EventHandler(pauseHandler);

        // configure the stop button
        stop = new Button();
        stop.Location = new Point(210, 75);
        stop.Size = new Size(60, 30);
        stop.Enabled = false;
        stop.Text = "Stop";
        stop.Click += new EventHandler(stopHandler);

        // add the controls
        Controls.Add(stopwatchLabel);
        Controls.Add(elapsedTimeOutput);
        Controls.Add(start);
        Controls.Add(pause);
        Controls.Add(stop);

        // event handler for window closing event
        this.FormClosing += new FormClosingEventHandler(stopwatchFormClosing);
    }

    void startHandler(object sender, EventArgs e){
        //Console.WriteLine("startHandler");
        // change button states and clear found text
        start.Enabled = false;
        pause.Enabled = true;
        stop.Enabled = true;
        elapsedTimeOutput.Text = "";

        // Start a background thread to count prime numbers
        stopLoop = false;
        stopwatchThread = new Thread(new ThreadStart(runStopwatch));
        stopwatchThread.IsBackground = true;
        stopwatchThread.Start();
    }

    void pauseHandler(object sender, EventArgs e){
        // if thread was paused set the new start time to now, update flag and text, release semaphore
        if(pauseStatus){
            startTime = DateTime.Now;
            stopwatchSuspend.Release();
            pauseStatus = false;
            pause.Text = pauseResume[0];
        }
        // if thread was running claim semaphore, update flag and text, add accumulated time to offset
        else{
            stopwatchSuspend.WaitOne();
            pauseStatus = true;
            pause.Text = pauseResume[1];
            offset += DateTime.Now.Subtract(startTime);
        }
    }

    void stopHandler(object sender, EventArgs e){
        // stop the outstanding thread after claiming semaphore
        stopLoop = true;
        if(pauseStatus)
            stopwatchSuspend.Release();

        // reset the button states
        start.Enabled = true;
        pause.Enabled = false;
        pause.Text = "Pause";
        pauseStatus = false;
        stop.Enabled = false;
        stopwatchThread = null;
    }

    void runStopwatch(){
        startTime = DateTime.Now;
        offset = startTime.Subtract(startTime);
        int hours, minutes, seconds, milliseconds;
        string timeOut;

        while(!stopLoop){
            elapsed = DateTime.Now.Subtract(startTime) + offset;
            hours = elapsed.Hours;
            minutes = elapsed.Minutes;
            seconds = elapsed.Seconds;
            milliseconds = elapsed.Milliseconds;

            timeOut = String.Format("{0}:{1}:{2}.{3}", hours, minutes, seconds, milliseconds);

            elapsedTimeOutput.Text = timeOut;
            Thread.Sleep(50);
            stopwatchSuspend.WaitOne();
            stopwatchSuspend.Release();
            if (stopLoop){
                continue;
            }
        }

        // update button status
        start.Enabled = true;
        pause.Enabled = false;
        stop.Enabled = false;
    }

    // enables launch button when prime thread is closed
    void stopwatchFormClosing(object sender, FormClosingEventArgs e){
        // tell the stopwatch loop to stop
        stopLoop = true;
        if(pauseStatus)
            stopwatchSuspend.Release();

        // update status on launcher button
        this.callback.stopwatchLauncherButton(true);
    }
}

class primeForm : Form{
    // create form components
    Label promptLabel;
    TextBox numberInput;
    TextBox primesFound;
    Button start;
    Button pause;
    Button stop;
    launcherForm callback;
    bool pauseStatus;
    Thread primeThread;
    int endNum;
    string[] pauseResume;
    private static Semaphore threadSuspend;

    public primeForm(launcherForm parent){
        // assign the callback window to the parent and set initial states
        callback = parent;
        pauseStatus = false;
        pauseResume = new string[2]{"Pause", "Resume"};
        threadSuspend = new Semaphore(1, 1);

        // set the form's style properties
        Text = "Count Primes";
        ClientSize = new System.Drawing.Size(300, 160);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        // configure the prompt label
        promptLabel = new Label();
        promptLabel.Location = new Point(15, 30);
        promptLabel.Size = new Size(170, 16);
        promptLabel.Text = "Calculate prime numbers from 2 to";

        // configure the number input box
        numberInput = new TextBox();
        numberInput.Location = new Point(184, 25);
        numberInput.Size = new Size(50, 20);
        numberInput.Name = "Number";

        // configure the output primes box
        primesFound = new TextBox();
        primesFound.Location = new Point (50, 65);
        primesFound.Size = new Size(200, 20);
        primesFound.Name = "Primes Found";
        primesFound.ReadOnly = true;

        // configure start button
        start = new Button();
        start.Location = new Point(30, 105);
        start.Size = new Size(60, 30);
        start.Text = "Start";
        start.Click += new EventHandler(startHandler);

        // configure the pause button
        pause = new Button();
        pause.Location = new Point(120, 105);
        pause.Size = new Size(60, 30);
        pause.Enabled = false;
        pause.Text = pauseResume[0];
        pause.Click += new EventHandler(pauseHandler);

        // configure the stop button
        stop = new Button();
        stop.Location = new Point(210, 105);
        stop.Size = new Size(60, 30);
        stop.Enabled = false;
        stop.Text = "Stop";
        stop.Click += new EventHandler(stopHandler);

        // add the controls
        Controls.Add(promptLabel);
        Controls.Add(numberInput);
        Controls.Add(primesFound);
        Controls.Add(start);
        Controls.Add(pause);
        Controls.Add(stop);

        // event handler for window closing event
        this.FormClosing += new FormClosingEventHandler(primeFormClosing);
    }

    void startHandler(object sender, EventArgs e){
        // input check for valid numnber
        try{
            endNum = Convert.ToInt32(numberInput.Text);
        }
        catch(FormatException){
            MessageBox.Show("Please enter a number greater than 2");
            return;
        }

        if (endNum < 3) {
            MessageBox.Show ("Please enter a number greater than 2");
            return;
        }

        // change button states and clear found text
        start.Enabled = false;
        pause.Enabled = true;
        stop.Enabled = true;
        primesFound.Text = "";

        // Start a background thread to count prime numbers
        primeThread = new Thread(new ThreadStart(calculatePrimes));
        primeThread.IsBackground = true;
        primeThread.Start ();
    }

    void pauseHandler(object sender, EventArgs e){
        // if status is currently paused
        if (pauseStatus){
            // free the semaphore, change the flag, and update button text
            threadSuspend.Release();
            pauseStatus = false;
            pause.Text = pauseResume[0];

        }
        // if the status is currently running
        else{
            // lock the semaphore, change the flag, and update button text
            threadSuspend.WaitOne();
            pauseStatus = true;
            pause.Text = pauseResume[1];
        }
    }

    void stopHandler(object sender, EventArgs e){
        // stop the outstanding thread after claiming semaphore
        if(!pauseStatus)
            threadSuspend.WaitOne();
        if (primeThread != null && primeThread.IsAlive){
            primeThread.Abort();
            primeThread.Join();
        }
        threadSuspend.Release();

        // reset the button states
        start.Enabled = true;
        pause.Enabled = false;
        pause.Text = "Pause";
        pauseStatus = false;
        stop.Enabled = false;
        primeThread = null;
    }

    void calculatePrimes(){
        // create an array to store if each number is a prime or not
        BitArray bits = new BitArray(endNum + 1, true);

        // find the largest possible factor for the given number by taking the square root
        int largestFactor = Convert.ToInt32(Math.Sqrt(endNum));

        // iteratre through each possible factor of given number updating if it's prime
        for (int i = 2; i <= largestFactor; i++) {
                threadSuspend.WaitOne();
                threadSuspend.Release();
            if (bits[i]){
                for (int j = i * i; j <= endNum; j += i){
                    threadSuspend.WaitOne();
                    threadSuspend.Release();
                    bits[j] = false;
                }
            }

            // update the possible number of primes in the output box
            int possiblePrimes = 0;
            for (int k = 2; k <= endNum; k++){
                threadSuspend.WaitOne();
                threadSuspend.Release();

                if(bits[k])
                    possiblePrimes++;
            }
            primesFound.Text = possiblePrimes.ToString ();
        }

        // update button status
        start.Enabled = true;
        pause.Enabled = false;
        stop.Enabled = false;
    }

    // enables launch button when prime thread is closed
    void primeFormClosing(object sender, FormClosingEventArgs e){
        // claim semaphore and then clean up outstanding thread
        if(!pauseStatus){
            threadSuspend.WaitOne();
            if (primeThread != null && primeThread.IsAlive){
                primeThread.Abort();
                primeThread.Join();
            }
            threadSuspend.Release();
        }
        else{
            if (primeThread != null && primeThread.IsAlive){
                primeThread.Abort();
                primeThread.Join();
            }
            threadSuspend.Release();
        }

        // release semaphore resources
        threadSuspend.Dispose();

        // update status on launcher button
        this.callback.primeLauncherButton(true);
    }
}
