using System.Collections;
using System.IO;
using System.Media;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace POE_PART2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        // creating instances
        ArrayList reply = new ArrayList();
        ArrayList ignore = new ArrayList();
        ArrayList add_answers = new ArrayList();


        // storing the username
        string userName = string.Empty;
        // this is to handle follow up questions
        string lastTopic = string.Empty;
        // this will store what the user is interested in
        string userInterests = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
            // Methods.ShowAsciiArt();

            //  Response class handles loading the reply and ignore lists
            new Response(reply, ignore);

            PlayGreeting();
        }

        // plays the welcome audio on startup
        private void PlayGreeting()
        {
            try
            {
                string audioPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Cyber Bot.wav");
                SoundPlayer player = new SoundPlayer(audioPath);
                player.Play();
            }
            catch (Exception e)
            {
                MessageBox.Show($"There was a problem playing the audio: {e.Message}");
            }
        }

        // fires when the user clicks Submit Username
        private void submit_name(object sender, RoutedEventArgs e)
        {// start of submit_name method

            // temp variables
            string filename = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "user_names.txt");

            // auto create the file if it doesn't exist
            if (!File.Exists(filename))
            {
                File.AppendAllText(filename, "auto_create\n");
            }

            // get the name from the input
            string name = user_name.Text.Trim();

            // make sure the user actually typed something
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Please enter a valid name.");
                return;
            } // this is to make sure the user doesnt type a name lower than two characters long 
            if (name.Length < 2)
            {
                MessageBox.Show("Your name shoud be longer than two characters long");
                return;
            }// making sure the sure the users name ony contains alphabets, numbers and symbols are not allowed
            if (!Regex.IsMatch(name, @"^[a-zA-Z]+$"))
            {
                MessageBox.Show("Name should only conatain alphabets no numbers or symbols");
                return;
            }

            // check if this user has visited before
            bool found = check_name(name);

            if (!found)
            {
                // save the new user
                File.AppendAllText(filename, name + "\n");
                MessageBox.Show("Welcome " + name + "!");
                error_method("ChatBot", "Hey " + name + ", welcome to the Cyber Security Bot!(Type 'quit' to exit application)");
            }
            else
            {
                error_method("ChatBot", "Hey " + name + ", welcome back! How can I help you today?(Type 'quit' to exit application))");
            }

            // switch to the chat screen
            name_grid.Visibility = Visibility.Hidden;
            chats_grid.Visibility = Visibility.Visible;

            // assign username globally
            userName = name;

        }// end of submit_name method

        // checks if the user has visited before
        private bool check_name(string name)
        {// start of check_name method

            string fileName = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "user_names.txt");
            bool found = false;

            // create the file if it's missing
            if (!File.Exists(fileName))
            {
                File.Create(fileName).Close();
            }

            // read all saved usernames
            string[] names = File.ReadAllLines(fileName);

            foreach (string name_found in names)
            {
                if (name_found.ToLower() == name.ToLower())
                {
                    found = true;
                    MessageBox.Show("Welcome back " + name_found + "!!");
                    break;
                }
            }

            return found;

        }// end of check_name method

        // fires when the user clicks Send
        private void Send(object sender, RoutedEventArgs e)
        {// start of send method

            // get the user's input
            string questions = question.Text.Trim();

            // show what the user typed in the chat
            error_method(userName, questions);

            // clear the input box straight away
            question.Clear();

            string sentiment = Methods.check_sentiment(questions.ToLower());

            if (sentiment != string.Empty)
            {
                // respond to their emotion warmly
                error_method("ChatBot", sentiment);

                // now automatically find a relevant tip based on what they mentioned
                // so they don't have to ask again — this is what the brief asks for
                string topic_tip = Methods.get_topic_tip(questions.ToLower(), reply);

                if (topic_tip != string.Empty)
                {
                    // share the tip straight away as a follow up
                    error_method("ChatBot", "Here's a tip for you: " + topic_tip);
                }

                // clear the input and stop here — no need to run the keyword search
                chats.ScrollIntoView(chats.Items[chats.Items.Count - 1]);
                return;
            }

            // make sure the user typed something
            if (questions == "")
            {
                error_method("ChatBot", "Please enter a question.");
                return;
            }
            if (questions == "quit") // when the user types quit the application should shut down 
            {
                Application.Current.Shutdown();
                return;
            }

            // split the input into individual words
            string[] words = questions.Split(' ');

            bool found = false;
            string message = string.Empty;
            Random indexer = new Random();

            ArrayList per_word = new ArrayList();
            ArrayList answers_found = new ArrayList();

            // try to match the full sentence first
            foreach (string answer in reply)
            {
                if (answer.ToLower().Contains(questions.ToLower()))
                {
                    found = true;
                    per_word.Add(answer);
                }
            }

            // if full sentence matched pick ONE random answer and stop
            if (found && per_word.Count > 0)
            {
                int indexing = indexer.Next(0, per_word.Count);
                answers_found.Add(per_word[indexing]);
            }
            else
            {
                // fall back to word by word only if full sentence failed
                foreach (string word in words)
                {// start of main foreach

                    bool wordFound = false;
                    per_word.Clear();

                    if (!ignore.Contains(word.ToLower()))
                    {// start of check word if

                        per_word.Clear();

                        // check if the user mentioned they are interested in something
                        if (word.ToLower().Contains("interested"))
                        {// start of interest if

                            string store_interests = string.Empty;
                            bool found_interest = false;

                            foreach (string interest in words)
                            {
                                if (!ignore.Contains(interest.ToLower()) && interest.ToLower() != "interested")
                                {
                                    found_interest = true;
                                    store_interests += interest + ", ";
                                    found = true;
                                }
                            }
                            if (!string.IsNullOrEmpty(userInterests) && answers_found.Count > 0)
                            {   // the bot must randomy recall information, theres  a 30% chance so we can avoid repetition 
                                if (new Random().Next(0, 10) < 5) 
                                {// memory and recall is active here, the bot will collect user interest and then recall it later on in the conversation
                                    string recallMessage = "\n\nAs someone interested in " + userInterests +
                                                         ", I recommend you pay special attention to the security settings on your account"; 
                                    answers_found.Add(recallMessage);
                                }
                            }

                            if (found_interest)
                            {
                                userInterests = store_interests.TrimEnd(',', ' ');   // Saves users interest into memory
                                string filename = System.IO.Path.Combine(
                                    AppDomain.CurrentDomain.BaseDirectory, "interested_topic.txt");
                                File.AppendAllText(filename,
                                    userName + ": " + store_interests.TrimEnd(',', ' ') + "\n");
                                answers_found.Add("Great! I'll remember that you are interested in " +
                                    store_interests.TrimEnd(',', ' ') + "."); // tells the user that it now knows their interest 
                            }
                            else
                            {
                                answers_found.Add("Sorry, please make sure the topics are cyber related.");
                            }

                            continue;

                        }// end of interest if
                        per_word.Clear();


                        // search reply list for this single word
                 
                        if (wordFound && per_word.Count > 0)
                        {
                            int indexing = indexer.Next(0, per_word.Count);
                            answers_found.Add(per_word[indexing]); // random answers are given based on the response class

                        }

                        foreach (string answer in reply)
                        {
                            if (answer.ToLower().StartsWith(word.ToLower() + " "))
                            {
                                wordFound = true;
                                found = true;
                                per_word.Add(answer);
                            }
                        }

                        if (wordFound && per_word.Count > 0)
                        {
                            int indexing = indexer.Next(0, per_word.Count);
                            answers_found.Add(per_word[indexing]);
                            lastTopic = word.ToLower(); // you must remember this topic for follow up questions
                            
                        }


                        string lowerQuestion = questions.ToLower();
                        if (lowerQuestion.Contains("more") || // whenever the user ask one of these questions the bot will answer 
                        lowerQuestion.Contains("another") ||
                        lowerQuestion.Contains("explain") ||
                        lowerQuestion.Contains("tell me more"))
                        {

                            if (!string.IsNullOrEmpty(lastTopic) && !found)
                            {

                                answers_found.Add(Methods.GetMoreInfo(lastTopic, reply));
                                found = true;

                            }
                        }

                    }// end of check word if

                }// end of main foreach

            }// end of else


            // show all the answers we found
            if (found && answers_found.Count > 0)
            {// start of found if true

                foreach (string per_answer in answers_found)
                {
                    message += per_answer + "\n";
                }

                error_method("ChatBot", message);
                chats.ScrollIntoView(chats.Items[chats.Items.Count - 1]);

            }// end of found if true
            else
            {
                error_method("ChatBot", "Hmm, I didn't quite get that. Could you try rephrasing?");
            }

        }// end of send method

        // displays a message in the ListView with colour
        private void error_method(string name, string message)
        {// start of error method
         // This method shows messages in different colours:
         // Green for ChatBot, Red/Orange for User

            bool isBot = name.ToLower() == "chatbot";

            chats.Items.Add(
                new TextBlock
                {
                    Padding = new Thickness(6, 4, 6, 4),
                    TextWrapping = TextWrapping.Wrap,
                    Inlines =
                    {
                new Run
                {
                    Text = name + " : ",
                    Foreground = isBot
                        ? (Brush)new SolidColorBrush(Color.FromRgb(0x00, 0xFF, 0x9C)) // green for bot
                        : (Brush)new SolidColorBrush(Color.FromRgb(0xFF, 0x79, 0x79)), // soft red for user
                    FontWeight = FontWeights.Bold
                },
                new Run
                {
                    Text = message,
                    Foreground = isBot
                        ? (Brush)new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)) // light white for bot
                        : (Brush)new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0xC8))  // light pink for user
                }
                    }
                }
            );

        }// end of error method
    }
}