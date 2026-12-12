# Advanced Software Engineering
## Semester 1 2026

Fill in your details and get them correct, delete this line when done. Correctly filling in ReadMe.md is generously part of the marking scheme!
# Name: [Nishant Khadgi]
# Group: [ASE Group (L6)]
# Course: [Advanced Software Engineering]

### [YouTube Demo Link for Assignment1](https://youtu.be/CROPq7CRPeg)

### [YouTube Demo Link for Assignment2](https://insertYourLinkHere)

Feel free to delete any of the information below to tidy up your readme, but do not delete the above information as it is used for marking and do not delete any files in the repo as some are used for building documentation for your assignments.


[Details on how to create a project in these repo directories.](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/VisualStudioProjects.md)

## Assignments

You must be logged into myBeckett to view the assignment spec. Sync your browswer with your LBU account.

[Assignment Specification](https://leedsbeckett-my.sharepoint.com/:b:/g/personal/d_mullier_leedsbeckett_ac_uk/IQAfMN9DgVEdQJIvbNKtkIhCAe4herw6o4nj_Iun4tXZeNU?e=JiytOR)

**See The Assignment Specification for assignment dates**. They are not repeated here becuase software engineers do not repeat things as this leads to bugs.
### [Useful Links for the Assignments](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/UsefulLinks.md).
These links are likely to be updated as more information is added, so check reqularly.
## Assignment 1: AI Programming 3D Star Chart
See the assignment spec for details. You are expected to implement a 3D star chart using AI programming techniques. The star chart should allow users to visualise stars in a three-dimensional space, with features such as zooming, rotating and filtering based on star properties.

You must explain your code in your demo or you will be asked to do it again/a live demo.

### AI choice and Environment Setup (Assignment 1)

I used **ChatGPT in a web browser** for coding help, explanations, troubleshooting, and project guidance. The model label shown in ChatGPT was: GPT -6 Luna High.

I completed the local LLM setup in class, but I used ChatGPT for this project. The application does not connect to a local LLM.

I used Visual Studio with the .NET 8 SDK to build and run the WPF application.

### Running the project

Open `01Assignment1_AIprogramming_3DstarChart/StarChart/StarChartDemo.sln` in Visual Studio, wait for the project to load, then run it.

### Main code files

- `Models/Star.cs` — stores information about one star.
- `Models/NearbyStarEntry.cs` — stores information shown in the nearby-star list.
- `Services/StarCollection.cs` — loads the CSV and creates catalogue names.
- `Controls/StarfieldRenderer.cs` — draws the stars and chart.
- `MainWindow.xaml` and `MainWindow.xaml.cs` — define the screen and handle the app’s controls and interactions.

The star data is in `01Assignment1_AIprogramming_3DstarChart/Data/bigstarchart.csv`. Its source note is in `DATA-SOURCE.txt`.

### Star Comparison (Feature 4)
Select a star and set it as A, then select another star and set it as B. The app compares their distance from Sol and apparent magnitude, and reports which is closer and which appears brighter. Use **Clear comparison** to reset it.


### AI records

`AI_programming_log.md` records coding prompts and replies.  
`AI_domainExpert_log.md` records questions and replies about astronomy and star data.

Edit the YouTube Link above, the part in the square brackets is the text you see and doesn't need to change. Put the url of your demo inside the round brackets and check it clicks through to your demo.

## Assignment 2: BOOSE Programming Language interpreter
See the assignment spec for details. You are expected to implement an interpreter for the BOOSE programming language. The interpreter should be able to parse and execute BOOSE code, handling various constructs such as variables, loops, conditionals, and functions.

You must explain your code in your demo or you will be asked to do it again/a live demo.

Edit the YouTube Links above, the part in the square brackets is the text you see and doesn't need to change. Put the url of your demo inside the round brackets and check it clicks through to your demo.

# Submitting Assignments
This applies to **both** assignments.

**You MUST do all of these steps or you will lose marks**. All details are in the **Assignment Specification**.

Apologies if this all seems a bit patronising but every year I get a handful who take longer to process than everyone else combined because they don't read instructions.
### All code must be part of the Classroom50 Classroom, using the this template repo. You should not commit after the deadline.
### You must provide a YouTube Demo that is uploaded as public but unlistable and the link must be provided in this README.md file above (edit the link). 
The demo should showcase the functionality of your assignments and demonstrate your understanding of the code. You must use a microphone and explain your code. 
See Assignment Specification and [YouTube demo software document](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/Recording_A_YouTube_Demo.md)
### You MUST submit links to your video, repo and upload your source code directory to **myBeckett**, this is the official submission that records your hand in time, 
If you do not do this on time it is officially not handed in/late.

[University's Flexible Submission Policy](https://drive.google.com/file/d/108-9vWaaakjDZKFBI6SffSGaSzmYbNJk/view?usp=sharing)

[University's Extenuating Circumstance Policy](https://www.leedsbeckett.ac.uk/student-information/exams-assessments-and-awards/mitigation-and-extenuating-circumstances/)

**Module Leaders cannot give out extensions, so don't ask, instead click the above link**

